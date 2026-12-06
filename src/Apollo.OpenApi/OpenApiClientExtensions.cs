using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Com.Ctrip.Framework.Apollo.OpenApi;

internal static class OpenApiClientExtensions
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new ApolloDateTimeConverter());
        return options;
    }

    private sealed class ApolloDateTimeConverter : JsonConverter<DateTime>
    {
        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var value = reader.GetString();
            return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date)
                ? date
                : throw new JsonException($"Invalid Apollo date: {value}");
        }

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value);
    }

    extension(IOpenApiClient client)
    {
        public async Task<TResponse?> Get<TResponse>(string url, CancellationToken cancellationToken) where TResponse : class
        {
            using var httpClient = client.CreateHttpClient();
            using var response = await httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.NotFound) return null;

            await AssertResponse(response).ConfigureAwait(false);

            var body = await ReadContent(response, cancellationToken).ConfigureAwait(false);
            return string.IsNullOrWhiteSpace(body) ? default : JsonSerializer.Deserialize<TResponse>(body!, Options);
        }

        public async Task<bool> Delete(string url, CancellationToken cancellationToken)
        {
            using var httpClient = client.CreateHttpClient();
            using var response = await httpClient.DeleteAsync(url, cancellationToken).ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.NotFound) return false;

            await AssertResponse(response).ConfigureAwait(false);

            return true;
        }

        public async Task<TResponse?> Post<TResponse>(string url, object data, CancellationToken cancellationToken)
        {
            using var httpClient = client.CreateHttpClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = JsonContent.Create(data, options: Options)
            };
            using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);

            await AssertResponse(response).ConfigureAwait(false);

            var body = await ReadContent(response, cancellationToken).ConfigureAwait(false);
            return string.IsNullOrWhiteSpace(body) ? default : JsonSerializer.Deserialize<TResponse>(body!, Options);
        }

        public async Task Send(string url, HttpMethod method, object data, CancellationToken cancellationToken)
        {
            using var httpClient = client.CreateHttpClient();
            using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(data, options: Options) };
            using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            await AssertResponse(response).ConfigureAwait(false);
        }

        public async Task<bool> Put(string url, CancellationToken cancellationToken)
        {
            using var httpClient = client.CreateHttpClient();
            using var request = new HttpRequestMessage(HttpMethod.Put, url);
            using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.NotFound) return false;

            await AssertResponse(response).ConfigureAwait(false);

            return true;
        }

        public async Task<TResponse?> Put<TResponse>(string url, object data, CancellationToken cancellationToken)
        {
            using var httpClient = client.CreateHttpClient();
            using var request = new HttpRequestMessage(HttpMethod.Put, url)
            {
                Content = JsonContent.Create(data, options: Options)
            };
            using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);

            await AssertResponse(response).ConfigureAwait(false);

            var body = await ReadContent(response, cancellationToken).ConfigureAwait(false);
            return string.IsNullOrWhiteSpace(body) ? default : JsonSerializer.Deserialize<TResponse>(body!, Options);
        }
    }

    private static async Task AssertResponse(HttpResponseMessage response)
    {
        if (response.StatusCode < HttpStatusCode.BadRequest) return;

        var body = await ReadContent(response, default).ConfigureAwait(false) ?? string.Empty;

        Exception ex;
        if (string.IsNullOrWhiteSpace(body))
        {
            ex = new ApolloOpenApiException(response.StatusCode, response.ReasonPhrase, body);
        }
        else
        {
            try
            {
                var msg = JsonSerializer.Deserialize<ExceptionMessage>(body, Options);

                ex = msg == null
                    ? new(response.StatusCode, response.ReasonPhrase, body)
                    : new ApolloOpenApiException(response.StatusCode,
                        string.IsNullOrEmpty(response.ReasonPhrase) ? msg.Exception : response.ReasonPhrase, msg.Message);
            }
            catch (Exception e)
            {
                ex = new ApolloOpenApiException(response.StatusCode, response.ReasonPhrase, body, e);
            }
        }

        throw ex;
    }

    private static async Task<string?> ReadContent(HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.Content == null) return null;
#if NET
        return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
#else
        return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
#endif
    }

    private sealed record ExceptionMessage(string Message, string Exception);
}
