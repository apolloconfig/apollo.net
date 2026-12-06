using Com.Ctrip.Framework.Apollo.Exceptions;

namespace Com.Ctrip.Framework.Apollo.Util.Http;

internal sealed class HttpUtil(IApolloOptions options) : IDisposable
{
    public Task<HttpResponse<T>> DoGetAsync<T>(Uri url, CancellationToken cancellationToken) =>
        DoGetAsync<T>(url, options.Timeout, cancellationToken);

    public async Task<HttpResponse<T>> DoGetAsync<T>(Uri url, int timeout, CancellationToken cancellationToken)
    {
        url.ThrowIfNull();

        var httpClient = new HttpClient(options.HttpMessageHandler, false)
        {
            Timeout = TimeSpan.FromMilliseconds(timeout > 0 ? timeout : options.Timeout)
        };

        if (!string.IsNullOrWhiteSpace(options.Secret))
            foreach (var header in Signature.BuildHttpHeaders(url, options.AppId, options.Secret!))
                httpClient.DefaultRequestHeaders.TryAddWithoutValidation(header.Key, header.Value);

        using var response = await httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);

        switch (response.StatusCode)
        {
            case HttpStatusCode.OK:
                var content = response.Content;
                if (content == null || !IsJsonContentType(content.Headers.ContentType?.MediaType))
                    throw new ApolloConfigException(
                        $"Response content type is not json: {content?.Headers.ContentType?.MediaType ?? "`empty`"}");

                return new(response.StatusCode,
                    await content.ReadFromJsonAsync<T>(JsonUtil.JsonSettings, cancellationToken).ConfigureAwait(false));

            case HttpStatusCode.NotModified:
                return new(response.StatusCode);
        }

        throw new ApolloConfigStatusCodeException(response.StatusCode, $"Get operation failed for {url}");

        static bool IsJsonContentType(string? mediaType) => !string.IsNullOrEmpty(mediaType) &&
#if NETFRAMEWORK
            mediaType!.Trim().Split('/')
#else
            new Microsoft.Extensions.Primitives.StringSegment(mediaType).Trim().Split(['/'])
#endif
                .Last().Equals("json", StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        if (options is IDisposable disposable) disposable.Dispose();
    }
}
