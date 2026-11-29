using Com.Ctrip.Framework.Apollo.Core;
using Com.Ctrip.Framework.Apollo.Enums;
using Com.Ctrip.Framework.Apollo.Foundation;
using Com.Ctrip.Framework.Apollo.Logging;
using System.Configuration;

namespace Com.Ctrip.Framework.Apollo.Util;

public class ConfigUtil : IApolloOptions, IApolloLabelOptions
{
    public static NameValueCollection? AppSettings { get; set; }

    private static readonly Func<Action<LogLevel, FormattableString, Exception?>> Logger = () => LogManager.CreateLogger(typeof(ConfigUtil));
    private static HttpMessageHandler _handler = new HttpClientHandler();
    private static ICacheFileProvider? _cacheFileProvider;

    private int _refreshInterval = 5 * 60 * 1000; // 5 minutes
    private int _timeout = 5000; // 5 seconds, c# has no connectTimeout but response timeout
    private int _startupTimeout = 30000;

    public ConfigUtil()
    {
        AppSettings ??= ConfigurationManager.AppSettings;

        InitRefreshInterval();
        InitTimeout();
        InitCluster();
        InitStartupTimeout();

        SpecialDelimiter = GetAppConfig(nameof(SpecialDelimiter))
            ?.Split([':'], StringSplitOptions.RemoveEmptyEntries);

        LocalIp = NetworkInterfaceManager.GetHostIp(PreferSubnet);
    }

    /// <summary>
    /// Get the config from app config via key
    /// </summary>
    /// <returns> the value or null if not found </returns>
    public static string? GetAppConfig(string key)
    {
        var environmentVariablePriority = key == "EnvironmentVariablePriority" ? "1" : GetAppConfig("EnvironmentVariablePriority");

        var key1 = "Apollo." + key;
        var key2 = "Apollo:" + key;
        var key3 = "Apollo__" + key;

        var appSettings = AppSettings ?? ConfigurationManager.AppSettings;

        string? value;
        if (environmentVariablePriority == "1" || string.Equals("true", environmentVariablePriority, StringComparison.OrdinalIgnoreCase))
        {
            value = Environment.GetEnvironmentVariable(key1);

            if (string.IsNullOrEmpty(value)) value = Environment.GetEnvironmentVariable(key2);

            if (string.IsNullOrEmpty(value)) value = Environment.GetEnvironmentVariable(key3);

            if (string.IsNullOrEmpty(value)) value = appSettings[key1];

            if (string.IsNullOrEmpty(value)) value = appSettings[key2];
        }
        else
        {
            value = appSettings[key1];

            if (string.IsNullOrEmpty(value)) value = appSettings[key2];

            if (string.IsNullOrEmpty(value)) value = Environment.GetEnvironmentVariable(key1);

            if (string.IsNullOrEmpty(value)) value = Environment.GetEnvironmentVariable(key2);

            if (string.IsNullOrEmpty(value)) value = Environment.GetEnvironmentVariable(key3);
        }

        return string.IsNullOrEmpty(value) ? null : value;
    }

    /// <summary>
    /// Get the app id for the current application.
    /// </summary>
    /// <returns> the app id or ConfigConsts.NO_APPID_PLACEHOLDER if app id is not available</returns>
    public string AppId
    {
        get
        {
            var appId = GetAppConfig(nameof(AppId));
            if (string.IsNullOrWhiteSpace(appId))
            {
                appId = ConfigConsts.NoAppidPlaceholder;
                Logger().Warn($"Apollo.AppId is not set, apollo will only load public namespace configurations!");
            }

            return appId!;
        }
    }

    /// <summary>
    /// Get the data center info for the current application.
    /// </summary>
    /// <returns> the current data center, null if there is no such info. </returns>
    public string? DataCenter => GetAppConfig(nameof(DataCenter));

    private void InitCluster()
    {
        // Load data center from app.config
        var cluster = GetAppConfig(nameof(Cluster));

        // Use data center as cluster
        if (string.IsNullOrWhiteSpace(cluster)) cluster = DataCenter;

        // Use default cluster
        if (string.IsNullOrWhiteSpace(cluster)) cluster = ConfigConsts.ClusterNameDefault;

        Cluster = cluster!;
    }

    /// <summary>
    /// Get the cluster name for the current application.
    /// </summary>
    /// <returns> the cluster name, or "default" if not specified </returns>
    public string Cluster { get; private set; } = ConfigConsts.ClusterNameDefault;

    /// <summary>
    /// Get the current environment.
    /// </summary>
    /// <returns> the env </returns>
    public Env Env => Enum.TryParse(GetAppConfig(nameof(Env)), true, out Env env) ? env : Env.Dev;

    public IReadOnlyCollection<string>? PreferSubnet => GetAppConfig("PreferSubnet")?.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries);

    public string LocalIp { get; }

    public string? Label => GetAppConfig(nameof(Label));

    public string MetaServer => GetAppConfig(nameof(MetaServer)) ?? MetaDomainHelper.GetDomain(Env);

    public string? Secret => GetAppConfig(nameof(Secret));

    public IReadOnlyCollection<string>? ConfigServer => GetAppConfig("ConfigServer")?.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries);

    private void InitTimeout()
    {
        var timeout = GetAppConfig(nameof(Timeout));

        if (string.IsNullOrWhiteSpace(timeout) || int.TryParse(timeout, out _timeout)) return;

        _timeout = 5000;

        Logger().Error($"Config for Apollo.Timeout is invalid: {timeout}");
    }

    public int Timeout => _timeout;

    private void InitRefreshInterval()
    {
        var refreshInterval = GetAppConfig(nameof(RefreshInterval));

        if (string.IsNullOrWhiteSpace(refreshInterval) || int.TryParse(GetAppConfig(nameof(RefreshInterval)), out _refreshInterval)) return;

        _refreshInterval = 5 * 60 * 1000;

        Logger().Error($"Config for Apollo.RefreshInterval is invalid: {refreshInterval}");
    }

    public int RefreshInterval => _refreshInterval;

    public string? LocalCacheDir => GetAppConfig(nameof(LocalCacheDir));

    public bool EnablePlaceholder => bool.TryParse(GetAppConfig(nameof(EnablePlaceholder)), out var enablePlaceholder) && enablePlaceholder;

    public ICacheFileProvider CacheFileProvider => _cacheFileProvider ??= new LocalPlaintextCacheFileProvider();

    private void InitStartupTimeout()
    {
        var startupTimeout = GetAppConfig(nameof(StartupTimeout));

        if (string.IsNullOrWhiteSpace(startupTimeout) || int.TryParse(startupTimeout, out _startupTimeout)) return;

        _startupTimeout = 30000;

        Logger().Error($"Config for Apollo.StartupTimeout is invalid: {startupTimeout}");
    }

    public int StartupTimeout => _startupTimeout;

    public IReadOnlyCollection<string>? SpecialDelimiter { get; }

    public HttpMessageHandler HttpMessageHandler => _handler;

    public static void UseHttpMessageHandler(HttpMessageHandler handler)
    {
        if (_handler == handler) return;

        Interlocked.Exchange(ref _handler, handler).Dispose();
    }

    public static void UseCacheFileProvider(ICacheFileProvider cacheFileProvider) => Interlocked.CompareExchange(ref _cacheFileProvider, cacheFileProvider, null);
}
