using Com.Ctrip.Framework.Apollo.Core;
using Com.Ctrip.Framework.Apollo.Core.Dto;
using Com.Ctrip.Framework.Apollo.Exceptions;
using Com.Ctrip.Framework.Apollo.Logging;
using Com.Ctrip.Framework.Apollo.Util;
using Com.Ctrip.Framework.Apollo.Util.Http;
using System.Web;

namespace Com.Ctrip.Framework.Apollo.Internals;

internal class ConfigServiceLocator : IDisposable
{
    private static readonly char[] MetaServerSeparator = [',', ';'];
    private static readonly Func<Action<LogLevel, FormattableString, Exception?>> Logger = () => LogManager.CreateLogger(typeof(ConfigServiceLocator));

    private readonly HttpUtil _httpUtil;
    private readonly IApolloOptions _options;
    private readonly Timer? _timer;
    private readonly CancellationTokenSource _cts = new();
    private IList<ServiceDto> _configServices = [];
    private Task? _updateConfigServicesTask;

    public ConfigServiceLocator(HttpUtil httpUtil, IApolloOptions configUtil)
    {
        _httpUtil = httpUtil;
        _options = configUtil;

        var serviceDtos = GetCustomizedConfigService(configUtil);

        if (serviceDtos == null || serviceDtos.Length < 1)
            _timer = new(SchedulePeriodicRefresh, null, 0, _options.RefreshInterval);
        else
            _configServices = serviceDtos;
    }

    private static ServiceDto[]? GetCustomizedConfigService(IApolloOptions configUtil) =>
        configUtil.ConfigServer?
            .Select(configServiceUrl => new ServiceDto
            {
                HomepageUrl = configServiceUrl.Trim(),
                InstanceId = configServiceUrl.Trim(),
                AppName = ConfigConsts.ConfigService
            })
            .ToArray();

    /// <summary>
    /// Get the config service info from remote meta server.
    /// </summary>
    /// <returns> the services dto </returns>
    public async Task<IList<ServiceDto>> GetConfigServices()
    {
        var services = _configServices;

        if (services.Count == 0) await UpdateConfigServices().ConfigureAwait(false);

        services = _configServices;

        return services.Count == 0 ? throw new ApolloConfigException($"No available config service") : services;
    }

    private async void SchedulePeriodicRefresh(object? state)
    {
        try
        {
            Logger().Debug($"refresh config services");

            await UpdateConfigServices().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Logger().Warn(ex);
        }
    }

    private Task UpdateConfigServices()
    {
        Task? task;
        if ((task = _updateConfigServicesTask) != null) return task;

        lock (this)
            if ((task = _updateConfigServicesTask) == null)
            {
                task = _updateConfigServicesTask = UpdateConfigServices(3, _cts.Token);

                _updateConfigServicesTask.ContinueWith(_ => _updateConfigServicesTask = null);
            }

        return task;
    }

    private async Task UpdateConfigServices(int times, CancellationToken cancellationToken)
    {
        var url = AssembleMetaServiceUrl();

        Exception? exception = null;

        for (var index = 0; index < Math.Max(url.Count, times); index++)
            try
            {
                var response = await _httpUtil.DoGetAsync<IList<ServiceDto>?>(url[index % url.Count], cancellationToken).ConfigureAwait(false);
                var services = response.Body;
                if (services == null || services.Count == 0) continue;

                _configServices = services;

                return;
            }
            catch (Exception ex)
            {
                Logger().Warn($"Update config service fail from {url[index % url.Count]}", ex);

                exception = ex;
            }

        throw new ApolloConfigException($"Get config services failed from \"{string.Join(", ", url)}\"", exception!);
    }

    private IReadOnlyList<Uri> AssembleMetaServiceUrl() =>
    [
        .. (_options.MetaServer?
            .Split(MetaServerSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(uri => Uri.TryCreate(uri, UriKind.Absolute, out _) ? uri : default)
            .Where(uri => uri != default)
            .DefaultIfEmpty(ConfigConsts.DefaultMetaServerUrl)
            .ToArray() ?? [ConfigConsts.DefaultMetaServerUrl])
        .Select(uri =>
        {
            var uriBuilder = new UriBuilder(uri?.TrimEnd('/') + "/services/config");
#if NETFRAMEWORK
            // 不要使用HttpUtility.ParseQueryString()，.NET Framework里会死锁
            var query = new Dictionary<string, string?>();
#else
            var query = HttpUtility.ParseQueryString(string.Empty);
#endif
            query["appId"] = _options.AppId;

            if (!string.IsNullOrEmpty(_options.LocalIp)) query["ip"] = _options.LocalIp;
#if NETFRAMEWORK
            uriBuilder.Query = QueryUtils.Build(query);
#else
            uriBuilder.Query = query.ToString();
#endif
            return uriBuilder.Uri;
        })
        .OrderBy(static _ => Guid.NewGuid())
    ];

    public void Dispose()
    {
        _timer?.Dispose();

        _cts.Cancel();

        _cts.Dispose();
    }
}
