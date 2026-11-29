namespace Com.Ctrip.Framework.Apollo.OpenApi;

public class NamespaceClient(Func<HttpClient> httpClientFactory, string appId, string env, string cluster, string @namespace) : OpenApiClient(httpClientFactory), INamespaceClient
{
    public string AppId { get; } = appId;

    public string Env { get; } = env;

    public string Cluster { get; } = cluster;

    public string Namespace { get; } = @namespace;
}
