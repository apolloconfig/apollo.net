namespace Com.Ctrip.Framework.Apollo.OpenApi;

public class AppClusterClient(Func<HttpClient> httpClientFactory, string appId) : OpenApiClient(httpClientFactory), IAppClusterClient
{
    public string AppId { get; } = appId;
}
