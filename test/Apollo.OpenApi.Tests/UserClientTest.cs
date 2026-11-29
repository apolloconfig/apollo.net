using Com.Ctrip.Framework.Apollo.OpenApi;
using Com.Ctrip.Framework.Apollo.OpenApi.Model;
using Xunit;

namespace Apollo.OpenApi.Tests;

[Collection("Apollo")]
public class UserClientTest(ApolloFixture fixture)
{
    [Fact]
    public async Task UserManagementRequiresPermission()
    {
        var client = new OpenApiFactory(new() { PortalUrl = fixture.Server.PortalUrl, Token = "local-test-token" })
            .CreateAppClusterClient("SampleApp");
        var error = await Assert.ThrowsAsync<ApolloOpenApiException>(() =>
            client.SearchUsers("apollo", cancellationToken: TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.Forbidden, error.Status);
    }

    [Fact]
    public async Task ManagesUsersWithConsumerPermission()
    {
        var client = new OpenApiFactory(new() { PortalUrl = fixture.Server.PortalUrl, Token = "local-user-management-token" })
            .CreateAppClusterClient("SampleApp");
        var name = "test" + Guid.NewGuid().ToString("N");
        var user = new User { Username = name, Password = "LocalTest987!", UserDisplayName = "Test User", Email = "test@example.com", Enabled = 1 };
        await client.SaveUser(user, true, "apollo", TestContext.Current.CancellationToken);
        var found = await client.GetUser(name, TestContext.Current.CancellationToken);
        Assert.NotNull(found);
        Assert.Equal(name, found.UserId);
        Assert.Equal(1, found.Enabled);
        var results = await client.SearchUsers(name, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(results);
        Assert.Contains(results, result => result.UserId == name);
        user.UserDisplayName = "Updated User";
        await client.SaveUser(user, false, "apollo", TestContext.Current.CancellationToken);
        Assert.Equal("Updated User", (await client.GetUser(name, TestContext.Current.CancellationToken))!.Name);
        user.Enabled = 0;
        await client.SetUserEnabled(user, "apollo", TestContext.Current.CancellationToken);
        Assert.Equal(0, (await client.GetUser(name, TestContext.Current.CancellationToken))!.Enabled);
    }
}
