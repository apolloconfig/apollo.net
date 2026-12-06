namespace Com.Ctrip.Framework.Apollo.OpenApi;

public class OpenApiFactory : IOpenApiFactory
{
    private static readonly Lazy<HttpMessageHandler> Handler = new(() => new HttpClientHandler());
    private readonly Func<HttpClient> _httpClientFactory;
    private readonly OpenApiOptions _options;
    private readonly Uri _baseUri;

    public OpenApiFactory(OpenApiOptions options) : this(options, () => Handler.Value, false) { }

    public OpenApiFactory(OpenApiOptions options, Func<HttpMessageHandler> httpMessageHandlerFactory)
        : this(options, httpMessageHandlerFactory, true) { }

    public OpenApiFactory(OpenApiOptions options, Func<HttpMessageHandler> httpMessageHandlerFactory, bool disposeHandler)
    {
        options.ThrowIfNull();
        options.PortalUrl.ThrowIfNull();
        options.Token.ThrowIfNull();

        _options = options;

        _baseUri = new UriBuilder(options.PortalUrl) { Path = "/openapi/v1/" }.Uri;

        _httpClientFactory = CreateHttpClient(httpMessageHandlerFactory, disposeHandler);
    }

    private Func<HttpClient> CreateHttpClient(Func<HttpMessageHandler> httpMessageHandlerFactory, bool disposeHandler) =>
        () => new(httpMessageHandlerFactory(), disposeHandler)
        {
            BaseAddress = _baseUri,
            DefaultRequestHeaders =
            {
                Authorization = _options.Token!.StartsWith("apollo_pat_", StringComparison.Ordinal)
                    ? new("Bearer", _options.Token)
                    : new(_options.Token)
            },
            Timeout = TimeSpan.FromMilliseconds(_options.Timeout)
        };

    public IAppClusterClient CreateAppClusterClient(string appId) =>
        new AppClusterClient(_httpClientFactory, appId);

    public INamespaceClient CreateNamespaceClient(string appId, string env, string cluster, string @namespace) =>
        new NamespaceClient(_httpClientFactory, appId, env, cluster, @namespace);
}
