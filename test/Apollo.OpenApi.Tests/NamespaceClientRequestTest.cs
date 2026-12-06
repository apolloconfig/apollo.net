using Com.Ctrip.Framework.Apollo.OpenApi;
using Com.Ctrip.Framework.Apollo.OpenApi.Model;
using Xunit;

namespace Apollo.OpenApi.Tests;

public class NamespaceClientRequestTest
{
    [Fact]
    public async Task UpdateItemAcceptsLegacyConsumerTokenOperator()
    {
        var requests = new List<Request>();
        var client = CreateClient("local-test-token", requests);

        await client.UpdateItem(new()
        {
            Key = "key",
            Value = "value",
            DataChangeLastModifiedBy = "consumer"
        }, TestContext.Current.CancellationToken);

        Assert.Single(requests);
        Assert.Equal(HttpMethod.Put, requests[0].Method);
    }

    [Fact]
    public async Task UserTokenAllowsSingleItemWritesAndPublishingWithoutOperator()
    {
        var requests = new List<Request>();
        var client = CreateClient("apollo_pat_test1234_demo-only-secret", requests);

        await client.CreateItem(new() { Key = "new", Value = "value" }, TestContext.Current.CancellationToken);
        await client.UpdateItem(new() { Key = "new", Value = "updated" }, TestContext.Current.CancellationToken);
        await client.RemoveItem("new", cancellationToken: TestContext.Current.CancellationToken);
        await client.Publish(new() { ReleaseTitle = "release" }, TestContext.Current.CancellationToken);

        Assert.Equal(4, requests.Count);
        Assert.All(requests, request => Assert.Equal("Bearer", request.AuthorizationScheme));
        Assert.All(requests, request => Assert.DoesNotContain("operator=", request.Uri.Query));
    }

    private static INamespaceClient CreateClient(string token, List<Request> requests)
    {
        var factory = new OpenApiFactory(new()
        {
            PortalUrl = new("http://localhost:8070"),
            Token = token
        }, () => new RecordingHandler(requests));

        return factory.CreateNamespaceClient("SampleApp", "LOCAL", "default", "application");
    }

    private sealed class RecordingHandler(List<Request> requests) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
#if NET8_0_OR_GREATER
            var body = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
#else
            var body = request.Content == null ? null : await request.Content.ReadAsStringAsync();
#endif
            requests.Add(new(
                request.Method,
                request.RequestUri!,
                request.Headers.Authorization?.Scheme,
                body));

            var response = new HttpResponseMessage(request.Method == HttpMethod.Post
                ? HttpStatusCode.OK
                : HttpStatusCode.NoContent);
            if (request.Method == HttpMethod.Post)
                response.Content = new StringContent("{}", Encoding.UTF8, "application/json");
            return response;
        }
    }

    private sealed record Request(HttpMethod Method, Uri Uri, string? AuthorizationScheme, string? Body);
}
