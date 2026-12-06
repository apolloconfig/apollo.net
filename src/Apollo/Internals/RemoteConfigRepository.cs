using Com.Ctrip.Framework.Apollo.Core.Dto;
using Com.Ctrip.Framework.Apollo.Core.Utils;
using Com.Ctrip.Framework.Apollo.Exceptions;
using Com.Ctrip.Framework.Apollo.Logging;
using Com.Ctrip.Framework.Apollo.Util;
using Com.Ctrip.Framework.Apollo.Util.Http;
using System.Runtime.ExceptionServices;
using System.Web;

namespace Com.Ctrip.Framework.Apollo.Internals;

[DebuggerDisplay("remote {_options.AppId} {Namespace}")]
internal class RemoteConfigRepository : AbstractConfigRepository
{
    private static readonly Func<Action<LogLevel, FormattableString, Exception?>> Logger = () =>
        LogManager.CreateLogger(typeof(RemoteConfigRepository));

    private readonly ConfigServiceLocator _serviceLocator;
    private readonly HttpUtil _httpUtil;
    private readonly IApolloOptions _options;
    private readonly RemoteConfigLongPollService _remoteConfigLongPollService;
    private readonly Timer _timer;
    private readonly CancellationTokenSource _cts = new();
    private readonly SemaphoreSlim _syncLock = new(1, 1);

    private ApolloConfig? _configCache;
    private ServiceDto? _longPollServiceDto;
    private ApolloNotificationMessages? _remoteMessages;
    private ExceptionDispatchInfo? _syncException;

    public RemoteConfigRepository(string @namespace,
        IApolloOptions configUtil,
        HttpUtil httpUtil,
        ConfigServiceLocator serviceLocator,
        RemoteConfigLongPollService remoteConfigLongPollService) : base(@namespace)
    {
        _options = configUtil;
        _httpUtil = httpUtil;
        _serviceLocator = serviceLocator;
        _remoteConfigLongPollService = remoteConfigLongPollService;

        _timer = new(SchedulePeriodicRefresh);
    }

    public override async Task Initialize()
    {
        await SchedulePeriodicRefresh(true, _cts.Token).ConfigureAwait(false);

        _timer.Change(_options.RefreshInterval, _options.RefreshInterval);

        _remoteConfigLongPollService.Submit(Namespace, this);
    }

    public override Properties GetConfig()
    {
        _syncException?.Throw();

        return TransformApolloConfigToProperties(_configCache);
    }

    private async void SchedulePeriodicRefresh(object? state) =>
        await SchedulePeriodicRefresh(false, _cts.Token).ConfigureAwait(false);

    private async Task SchedulePeriodicRefresh(bool isFirst, CancellationToken cancellationToken)
    {
        try
        {
            Logger().Debug($"refresh config for namespace: {Namespace}");

            await Sync(isFirst, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _syncException = ExceptionDispatchInfo.Capture(ex);

            Logger().Warn($"refresh config error for namespace: {Namespace}", ex);
        }
    }

    private async Task Sync(bool isFirst, CancellationToken cancellationToken)
    {
        await _syncLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var previous = _configCache;
            var current = await LoadApolloConfig(isFirst, cancellationToken).ConfigureAwait(false);

            // reference equals means HTTP 304
            if (ReferenceEquals(previous, current))
            {
                _syncException = null;
                return;
            }

            Logger().Debug($"Remote Config refreshed!");
            _configCache = current;
            _syncException = null;

            await FireRepositoryChange(Namespace, GetConfig()).ConfigureAwait(false);
        }
        finally
        {
            _syncLock.Release();
        }
    }

    private async Task<ApolloConfig?> LoadApolloConfig(bool isFirst, CancellationToken cancellationToken)
    {
        var appId = _options.AppId;
        var cluster = _options.Cluster;
        var dataCenter = _options.DataCenter;
        var label = _options.Label;

        var configServices = await _serviceLocator.GetConfigServices().ConfigureAwait(false);

        Exception? exception = null;
        Uri? url = null;

        var notFound = false;
        for (var i = 0; i < (isFirst ? 1 : 2); i++)
        {
            var randomConfigServices = configServices.OrderBy(_ => Guid.NewGuid()).ToList();

            // Access the server which notifies the client first
            var longPollServiceDto = Interlocked.Exchange(ref _longPollServiceDto, null);

            if (longPollServiceDto != null) randomConfigServices.Insert(0, longPollServiceDto);

            foreach (var configService in randomConfigServices)
            {
                url = AssembleQueryConfigUrl(configService.HomepageUrl, appId, cluster, Namespace, dataCenter,
                    label, _remoteMessages, _configCache);

                Logger().Debug($"Loading config from {url}");

                try
                {
                    var response = await _httpUtil.DoGetAsync<ApolloConfig?>(url, cancellationToken).ConfigureAwait(false);

                    if (response.StatusCode == HttpStatusCode.NotModified)
                    {
                        Logger().Debug($"Config server responds with {304} HTTP status code.");
                        return _configCache ?? throw new ApolloConfigException($"Config server returned 304 without a cached configuration for {Namespace}");
                    }

                    var result = response.Body ?? throw new ApolloConfigException($"Config server returned an empty response for {Namespace}");
                    try
                    {
                        ApplyConfiguration(result, _configCache);
                    }
                    catch (ApolloConfigException ex) when (_configCache != null)
                    {
                        Logger().Warn($"Invalid config response for {Namespace}, retrying with a full sync", ex);
                        var fullUrl = AssembleQueryConfigUrl(configService.HomepageUrl, appId, cluster, Namespace, dataCenter,
                            label, _remoteMessages, null);
                        var fullResponse = await _httpUtil.DoGetAsync<ApolloConfig?>(fullUrl, cancellationToken).ConfigureAwait(false);
                        result = fullResponse.Body ?? throw new ApolloConfigException($"Config server returned an empty full sync response for {Namespace}");
                        ApplyConfiguration(result, null);
                    }

                    Logger().Debug($"Loaded config for {Namespace}: {result?.Configurations?.Count ?? 0}");

                    return result;
                }
                catch (ApolloConfigStatusCodeException ex)
                {
                    var statusCodeException = ex;

                    // config not found
                    if (ex.StatusCode == HttpStatusCode.NotFound)
                    {
                        notFound = true;

                        statusCodeException = new(ex.StatusCode, $"Could not find config for namespace - appId: {appId}, cluster: {cluster}, namespace: {Namespace}, please check whether the configs are released in Apollo!");

                        Logger().Warn($"Could not find config for namespace - appId: {appId}, cluster: {cluster}, namespace: {Namespace}, please check whether the configs are released in Apollo!", statusCodeException);
                    }
                    else Logger().Warn(statusCodeException.FormattableMessage, statusCodeException);

                    exception = statusCodeException;
                }
                catch (Exception ex)
                {
                    Logger().Warn($"Load apollo config fail from {configService}", ex);

                    exception = ex;
                }
            }

            await Task.Delay(1000, cancellationToken).ConfigureAwait(false);
        }

        return notFound
            ? null
            : throw new ApolloConfigException(
                $"Load Apollo Config failed - appId: {appId}, cluster: {cluster}, namespace: {Namespace}, url: {url}",
                exception!);
    }

    internal static void ApplyConfiguration(ApolloConfig result, ApolloConfig? previous)
    {
        if (string.IsNullOrEmpty(result.ConfigSyncType) || result.ConfigSyncType == "FullSync")
        {
            if (result.Configurations == null)
                throw new ApolloConfigException($"Full sync response has no configurations");
            ValidateConfigurations(result.Configurations);
            return;
        }

        if (result.ConfigSyncType != "IncrementalSync" || previous?.Configurations == null ||
            result.ConfigurationChanges == null)
            throw new ApolloConfigException($"Invalid incremental config response: {result.ConfigSyncType}");

        var merged = new Dictionary<string, string>(previous.Configurations, StringComparer.Ordinal);
        foreach (var change in result.ConfigurationChanges)
        {
            if (change == null || string.IsNullOrEmpty(change.Key))
                throw new ApolloConfigException($"Invalid incremental config change");

            switch (change.ConfigurationChangeType?.Trim().ToUpperInvariant())
            {
                case "ADDED":
                case "MODIFIED":
                    if (change.NewValue == null)
                        throw new ApolloConfigException($"Missing value for incremental config change: {change.Key}");
                    merged[change.Key!] = change.NewValue;
                    break;
                case "DELETED":
                    merged.Remove(change.Key!);
                    break;
                default:
                    throw new ApolloConfigException($"Invalid incremental config change type: {change.ConfigurationChangeType}");
            }
        }

        ValidateConfigurations(merged);
        result.Configurations = merged;
    }

    private static void ValidateConfigurations(IDictionary<string, string> configurations)
    {
        try
        {
            _ = new Properties(configurations);
        }
        catch (ArgumentException ex)
        {
            throw new ApolloConfigException($"Config response contains conflicting keys", ex);
        }
    }

    private Uri AssembleQueryConfigUrl(string uri,
        string appId,
        string cluster,
        string? namespaceName,
        string? dataCenter,
        string? label,
        ApolloNotificationMessages? remoteMessages,
        ApolloConfig? previousConfig)
    {
        // Looks like .Net will handle all the url encoding for me...
        var path = $"/configs/{appId}/{cluster}/{namespaceName}";
        var uriBuilder = new UriBuilder(uri?.TrimEnd('/') + path);
#if NETFRAMEWORK
        // 不要使用HttpUtility.ParseQueryString()，.NET Framework里会死锁
        var query = new Dictionary<string, string?>();
#else
        var query = HttpUtility.ParseQueryString(string.Empty);
#endif
        if (previousConfig != null)
            query["releaseKey"] = previousConfig.ReleaseKey;

        if (!string.IsNullOrEmpty(dataCenter))
            query["dataCenter"] = dataCenter!;

        if (!string.IsNullOrEmpty(label))
            query["label"] = label!;

        var localIp = _options.LocalIp;
        if (!string.IsNullOrEmpty(localIp))
            query["ip"] = localIp;

        if (remoteMessages != null)
            query["messages"] = JsonUtil.Serialize(remoteMessages);
#if NETFRAMEWORK
        uriBuilder.Query = QueryUtils.Build(query);
#else
        uriBuilder.Query = query.ToString();
#endif
        return uriBuilder.Uri;
    }

    private static Properties TransformApolloConfigToProperties(ApolloConfig? apolloConfig) =>
        apolloConfig?.Configurations == null ? new() : new Properties(apolloConfig.Configurations);

    public async Task OnLongPollNotified(ServiceDto longPollNotifiedServiceDto,
        ApolloNotificationMessages remoteMessages)
    {
        _longPollServiceDto = longPollNotifiedServiceDto;
        _remoteMessages = remoteMessages;

        try
        {
            await Sync(false, _cts.Token).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Logger().Warn($"Sync config failed, will retry. Repository {GetType()}, reason: {ex.GetDetailMessage()}");
        }
    }

    private bool _disposed;

    protected override void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        if (disposing)
        {
            _timer.Dispose();

            _cts.Cancel();

            _cts.Dispose();
        }

        // 释放非托管资源
        _disposed = true;
    }
}
