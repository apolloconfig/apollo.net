using Com.Ctrip.Framework.Apollo.Core;
using Com.Ctrip.Framework.Apollo.Core.Dto;
using Com.Ctrip.Framework.Apollo.Core.Schedule;
using Com.Ctrip.Framework.Apollo.Enums;
using Com.Ctrip.Framework.Apollo.Exceptions;
using Com.Ctrip.Framework.Apollo.Logging;
using Com.Ctrip.Framework.Apollo.Util;
using Com.Ctrip.Framework.Apollo.Util.Http;
using System.Web;

namespace Com.Ctrip.Framework.Apollo.Internals;

internal class RemoteConfigLongPollService(ConfigServiceLocator serviceLocator, HttpUtil httpUtil,
    IApolloOptions configUtil) : IDisposable
{
    private static readonly Func<Action<LogLevel, FormattableString, Exception?>> Logger = () =>
        LogManager.CreateLogger(typeof(RemoteConfigLongPollService));

    private const long InitNotificationId = -1;
    private readonly ExponentialSchedulePolicy _longPollFailSchedulePolicyInSecond = new(1, 120);
    private readonly ExponentialSchedulePolicy _longPollSuccessSchedulePolicyInMs = new(100, 1000);
    private readonly ConcurrentDictionary<string, ISet<RemoteConfigRepository>> _longPollNamespaces = new();
    private readonly ConcurrentDictionary<string, long?> _notifications = new();

    private readonly ConcurrentDictionary<string, ApolloNotificationMessages>
        _remoteNotificationMessages = new(); // namespaceName -> watchedKey -> notificationId

    private CancellationTokenSource? _cts;

    public void Submit(string namespaceName, RemoteConfigRepository remoteConfigRepository)
    {
        var remoteConfigRepositories =
            _longPollNamespaces.GetOrAdd(namespaceName, _ => new HashSet<RemoteConfigRepository>());

        lock (remoteConfigRepositories) remoteConfigRepositories.Add(remoteConfigRepository);

        _notifications.TryAdd(namespaceName, InitNotificationId);

        if (_cts == null) StartLongPolling();
    }

    private void StartLongPolling()
    {
        if (Interlocked.CompareExchange(ref _cts, new(), null) != null) return;

        var restoreFlow = false;
        try
        {
            if (!ExecutionContext.IsFlowSuppressed())
            {
                ExecutionContext.SuppressFlow();
                restoreFlow = true;
            }

            var unused = DoLongPollingRefresh(configUtil.AppId, configUtil.Cluster, configUtil.DataCenter, _cts.Token);
        }
        catch (Exception ex)
        {
            var exception = new ApolloConfigException($"Schedule long polling refresh failed", ex);
            Logger().Warn(exception.GetDetailMessage());
        }
        finally
        {
            if (restoreFlow) ExecutionContext.RestoreFlow();
        }
    }

    private async Task DoLongPollingRefresh(string appId, string cluster, string? dataCenter,
        CancellationToken cancellationToken)
    {
        var random = new Random();
        ServiceDto? lastServiceDto = null;

        while (cancellationToken is not { IsCancellationRequested: true })
        {
            var sleepTime = 50; // default 50 ms
            Uri? url = null;
            try
            {
                if (lastServiceDto == null)
                {
                    var configServices = await serviceLocator.GetConfigServices().ConfigureAwait(false);
                    lastServiceDto = configServices[random.Next(configServices.Count)];
                }

                url = AssembleLongPollRefreshUrl(lastServiceDto.HomepageUrl, appId, cluster, dataCenter);

                Logger().Debug($"Long polling from {url}");

                var response = await httpUtil
                    .DoGetAsync<IReadOnlyCollection<ApolloConfigNotification>>(url, 600000, cancellationToken)
                    .ConfigureAwait(false);

                Logger().Debug($"Long polling response: {response.StatusCode}, url: {url}");

                if (response is { StatusCode: HttpStatusCode.OK, Body: not null })
                {
                    UpdateNotifications(response.Body);

                    UpdateRemoteNotifications(response.Body);

                    await Notify(lastServiceDto, response.Body).ConfigureAwait(false);
                    _longPollSuccessSchedulePolicyInMs.Success();
                }
                else
                    sleepTime = _longPollSuccessSchedulePolicyInMs.Fail();

                // try to load balance
                if (response.StatusCode == HttpStatusCode.NotModified && random.NextDouble() >= 0.5)
                    lastServiceDto = null;

                _longPollFailSchedulePolicyInSecond.Success();
            }
            catch (Exception ex)
            {
                lastServiceDto = null;

                var sleepTimeInSecond = _longPollFailSchedulePolicyInSecond.Fail();
                Logger().Warn(
                    $"Long polling failed, will retry in {sleepTimeInSecond} seconds. appId: {appId}, cluster: {cluster}, namespace: {string.Join(ConfigConsts.ClusterNamespaceSeparator, _longPollNamespaces.Keys)}, long polling url: {url}, reason: {ex.GetDetailMessage()}");

                sleepTime = sleepTimeInSecond * 1000;
            }
            finally
            {
                await Task.Delay(sleepTime, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task Notify(ServiceDto lastServiceDto, IReadOnlyCollection<ApolloConfigNotification>? notifications)
    {
        if (notifications == null || notifications.Count == 0) return;

        foreach (var notification in notifications)
        {
            var namespaceName = notification.NamespaceName;
            if (namespaceName == null) continue;

            // create a new list to avoid ConcurrentModificationException
            var toBeNotified = new List<RemoteConfigRepository>();
            if (_longPollNamespaces.TryGetValue(namespaceName, out var registries) && registries != null)
                toBeNotified.AddRange(registries);

            // since .properties are filtered out by default, so we need to check if there is any listener for it
            if (_longPollNamespaces.TryGetValue($"{namespaceName}.{ConfigFileFormat.Properties.GetString()}",
                    out registries) && registries != null)
                toBeNotified.AddRange(registries);

            if (!_remoteNotificationMessages.TryGetValue(namespaceName, out var originalMessages)) return;

            var remoteMessages = originalMessages.Clone();

            try
            {
                await Task.WhenAll(toBeNotified.Select(remoteConfigRepository =>
                    remoteConfigRepository.OnLongPollNotified(lastServiceDto, remoteMessages))).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Logger().Warn(ex);
            }
        }
    }

    private void UpdateNotifications(IEnumerable<ApolloConfigNotification> deltaNotifications)
    {
        foreach (var notification in deltaNotifications)
        {
            if (string.IsNullOrEmpty(notification.NamespaceName)) continue;

            var namespaceName = notification.NamespaceName;
            if (namespaceName != null && _notifications.ContainsKey(namespaceName))
                _notifications[namespaceName] = notification.NotificationId;

            // since .properties are filtered out by default, so we need to check if there is notification with .properties suffix
            var namespaceNameWithPropertiesSuffix = $"{namespaceName}.{ConfigFileFormat.Properties.GetString()}";
            if (_notifications.ContainsKey(namespaceNameWithPropertiesSuffix))
                _notifications[namespaceNameWithPropertiesSuffix] = notification.NotificationId;
        }
    }

    private void UpdateRemoteNotifications(IEnumerable<ApolloConfigNotification> deltaNotifications)
    {
        foreach (var notification in deltaNotifications)
            if (!string.IsNullOrEmpty(notification.NamespaceName) && notification.Messages is { Details.Count: >= 1 })
                _remoteNotificationMessages.GetOrAdd(notification.NamespaceName!, _ => new())
                    .MergeFrom(notification.Messages);
    }

    private Uri AssembleLongPollRefreshUrl(string? uri, string appId, string cluster, string? dataCenter)
    {
        var uriBuilder = new UriBuilder(uri?.TrimEnd('/') + "/notifications/v2");
#if NETFRAMEWORK
        // 不要使用HttpUtility.ParseQueryString()，.NET Framework里会死锁
        var query = new Dictionary<string, string?>();
#else
        var query = HttpUtility.ParseQueryString(string.Empty);
#endif
        query["appId"] = appId;
        query["cluster"] = cluster;
        query["notifications"] = AssembleNotifications(_notifications);

        if (!string.IsNullOrEmpty(dataCenter)) query["dataCenter"] = dataCenter!;

        var localIp = configUtil.LocalIp;
        if (!string.IsNullOrEmpty(localIp)) query["ip"] = localIp;
#if NETFRAMEWORK
        uriBuilder.Query = QueryUtils.Build(query);
#else
        uriBuilder.Query = query.ToString();
#endif
        return uriBuilder.Uri;
    }

    private static string AssembleNotifications(IDictionary<string, long?> notificationsMap) =>
        JsonUtil.Serialize(notificationsMap.Select(kvp => new ApolloConfigNotification
        {
            NamespaceName = kvp.Key,
            NotificationId = kvp.Value ?? InitNotificationId
        }));

    public void Dispose()
    {
        if (_cts == null) return;

        _cts.Cancel();
        _cts.Dispose();
    }
}
