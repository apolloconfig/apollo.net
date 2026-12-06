using Apollo.TestServer;
using Com.Ctrip.Framework.Apollo.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Apollo.OpenApi.Tests;

[Collection("Apollo")]
public class OpenApiFactoryTest(ApolloFixture fixture)
{
    [Fact]
    public async Task GetsOrganizations()
    {
        var client = new OpenApiFactory(new() { PortalUrl = fixture.Server.PortalUrl, Token = ApolloTestServer.Token })
            .CreateAppClusterClient(ApolloTestServer.AppId);
        var organizations = await client.GetOrganizations(TestContext.Current.CancellationToken);
        Assert.NotNull(organizations);
        Assert.Contains(organizations, organization => organization.OrgId == "TEST1" && organization.OrgName == "样例部门1");
        Assert.Contains(organizations, organization => organization.OrgId == "TEST2" && organization.OrgName == "样例部门2");
    }

    [Fact]
    public async Task UserAccessTokenAuthenticatesAgainstApollo3()
    {
        var client = new OpenApiFactory(new()
            {
                PortalUrl = fixture.Server.PortalUrl,
                Token = "apollo_pat_test1234_demo-only-secret"
            })
            .CreateNamespaceClient("SampleApp", "LOCAL", "default", "application");

        var capabilities = await client.GetUserTokenCapabilities(TestContext.Current.CancellationToken);
        Assert.NotNull(capabilities);
        Assert.Equal("apollo", capabilities.UserId);
        Assert.Contains("config:read", capabilities.Operations!);
        Assert.Contains("SampleApp", capabilities.AppIds!);
        Assert.Contains("LOCAL", capabilities.Envs!);
        Assert.Contains(capabilities.Actions!, action => action.Id == "item.get");
        var item = await client.GetItem("MaxValue", TestContext.Current.CancellationToken);
        Assert.NotNull(item);
        Assert.Equal("100", item.Value);
        var exception = await Assert.ThrowsAsync<ApolloOpenApiException>(() =>
            client.BatchDeleteItems(["MaxValue"], cancellationToken: TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.Forbidden, exception.Status);
    }

    [Fact]
    public async Task ExceptionTest()
    {
        Assert.Throws<ArgumentNullException>(() => new OpenApiFactory(new()));

        var exception = await Assert.ThrowsAsync<ApolloOpenApiException>(() =>
            new OpenApiFactory(new()
            {
                PortalUrl = fixture.Server.PortalUrl,
                Token = Guid.NewGuid().ToString("N")
            })
                .CreateAppClusterClient("abc").GetAppInfo(TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.Unauthorized, exception.Status);

        exception = await Assert.ThrowsAsync<ApolloOpenApiException>(() =>
            new OpenApiFactory(new()
            {
                PortalUrl = fixture.Server.PortalUrl,
                Token = "c18d0f7bc815c9e2d9699ee3216712a275b20a8d"
            })
                .CreateAppClusterClient("abc").GetAppInfo(TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.Unauthorized, exception.Status);

        exception = await Assert.ThrowsAsync<ApolloOpenApiException>(() =>
            new OpenApiFactory(new()
            {
                PortalUrl = fixture.Server.PortalUrl,
                Token = "c18d0f7bc815c9e2d9699ee3216712a275b20a8d"
            })
                .CreateNamespaceClient("apollo.net", "PRO", "test", "test")
                .GetNamespaceInfo(TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.Unauthorized, exception.Status);

        exception = await Assert.ThrowsAsync<ApolloOpenApiException>(() =>
            new OpenApiFactory(new()
            {
                PortalUrl = fixture.Server.PortalUrl,
                Token = "c18d0f7bc815c9e2d9699ee3216712a275b20a8d"
            })
                .CreateNamespaceClient("apollo.net", "DEV", "test", "test")
                .GetNamespaceInfo(TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.Unauthorized, exception.Status);
    }

    [Theory, MemberData(nameof(CreateOpenApiFactory))]
    public void CreateOpenApiFactoryTest(IOpenApiFactory factory)
    {
        Assert.NotNull(factory.CreateAppClusterClient("test"));

        Assert.NotNull(factory.CreateNamespaceClient("test", "DEV"));
    }

    public static IEnumerable<object[]> CreateOpenApiFactory()
    {
        yield return
        [
            new OpenApiFactory(new()
            {
                PortalUrl = new("http://localhost:8070"),
                Token = "e16e5cd903fd0c97a116c873b448544b9d086de9"
            })
        ];

        var services = new ServiceCollection();

        services.Configure<OpenApiOptions>(options =>
            {
                options.PortalUrl = new("http://localhost:8070");
                options.Token = "e16e5cd903fd0c97a116c873b448544b9d086de9";
            })
            .AddApolloOpenApi();

        var provider = services.BuildServiceProvider();

        yield return [provider.GetRequiredService<IOpenApiFactory>()];
    }
}
