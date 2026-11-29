using Com.Ctrip.Framework.Apollo.Core;
using Com.Ctrip.Framework.Apollo.Enums;
using Com.Ctrip.Framework.Apollo.Foundation;

namespace Com.Ctrip.Framework.Apollo;

public class ApolloOptions : IApolloOptions, IApolloLabelOptions, IDisposable
{
    private string? _cluster;

    public string AppId
    {
        get;
        set
        {
            LocalCacheDir ??= Path.Combine(ConfigConsts.DefaultLocalCacheDir, value);

            field = value;
        }
#pragma warning disable SA1500, SA1513
    } = ConfigConsts.NoAppidPlaceholder;
#pragma warning restore SA1513, SA1500

    /// <summary>
    /// Get the data center info for the current application.
    /// </summary>
    /// <returns> the current data center, null if there is no such info. </returns>
    public virtual string? DataCenter
    {
        get;
        set
        {
            field = value;

            if (string.IsNullOrEmpty(_cluster) && !string.IsNullOrEmpty(field))
                _cluster = field;
        }
    }

    /// <summary>
    /// Get the cluster name for the current application.
    /// </summary>
    /// <returns> the cluster name, or "default" if not specified </returns>
    public virtual string Cluster { get => _cluster ?? ConfigConsts.ClusterNameDefault; set => _cluster = value; }

    public IEnumerable<string>? Namespaces { get; set; }

    /// <summary>Default Dev</summary>
    public virtual Env Env { get; set; } = Env.Dev;

    private string? _localIp;
    private IReadOnlyCollection<string>? _preferSubnet;

    public virtual IReadOnlyCollection<string>? PreferSubnet
    {
        get => _preferSubnet;
        set
        {
            _preferSubnet = value;

            _localIp = null;
        }
    }

    public virtual string LocalIp
    {
        get => _localIp ??= NetworkInterfaceManager.GetHostIp(_preferSubnet);
        set => _localIp = value;
    }

    public string? Label { get; set; }

    /// <summary>Default http://localhost:8080</summary>
    public virtual string? MetaServer
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(field)) return field;

            return Meta.TryGetValue(Env.ToString(), out var meta) && !string.IsNullOrWhiteSpace(meta)
                ? meta
                : ConfigConsts.DefaultMetaServerUrl;
        }
        set => field = value == ConfigConsts.DefaultMetaServerUrl ? null : value;
    }

    public string? Secret { get; set; }

    public IReadOnlyCollection<string>? ConfigServer { get; set; }

    /// <summary>ms. Default 5000ms</summary>
    public virtual int Timeout { get; set; } = 5000; // 5 secondss

    /// <summary>ms. Default 300,000ms</summary>
    public virtual int RefreshInterval { get; set; } = 5 * 60 * 1000; // 5 minutes

    public string? LocalCacheDir { get; set; }

    public Dictionary<string, string> Meta { get; } = new(StringComparer.OrdinalIgnoreCase);

    public HttpMessageHandler HttpMessageHandler
    {
        get;
        set
        {
            if (field == value) return;

            Interlocked.Exchange(ref field, value).Dispose();
        }
#pragma warning disable SA1500, SA1513
    } = new HttpClientHandler();
#pragma warning restore SA1513, SA1500

    public ICacheFileProvider CacheFileProvider { get; set; } = new LocalPlaintextCacheFileProvider();

    /// <inheritdoc />
    public int StartupTimeout { get; set; } = 30000;

    public IReadOnlyCollection<string>? SpecialDelimiter { get; set; }

    public void Dispose()
    {
        HttpMessageHandler.Dispose();

        GC.SuppressFinalize(this);
    }
}
