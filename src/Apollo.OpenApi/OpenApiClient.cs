namespace Com.Ctrip.Framework.Apollo.OpenApi;

public class OpenApiClient(Func<HttpClient> httpClientFactory) : IOpenApiClient
{
    public HttpClient CreateHttpClient() => httpClientFactory();
}
