using Com.Ctrip.Framework.Apollo.OpenApi;
using Xunit;

namespace Apollo.OpenApi.Tests;

[Collection("Apollo")]
public class PermissionClientTest(ApolloFixture fixture)
{
    [Fact]
    public async Task ListsRoleUsers()
    {
        var client = new OpenApiFactory(new() { PortalUrl = fixture.Server.PortalUrl, Token = "local-test-token" })
            .CreateAppClusterClient("SampleApp");
        var token = TestContext.Current.CancellationToken;
        var app = await client.GetAppRoleUsers(token);
        Assert.NotNull(app);
        Assert.Equal("SampleApp", app.AppId);
        Assert.Contains(app.MasterUsers!, user => user.UserId == "apollo");
        var ns = await client.GetNamespaceRoleUsers("application", token);
        Assert.NotNull(ns);
        Assert.Equal("application", ns.NamespaceName);
        Assert.Contains(ns.ModifyRoleUsers!, user => user.UserId == "apollo");
        var env = await client.GetEnvNamespaceRoleUsers("LOCAL", "application", token);
        Assert.NotNull(env);
        Assert.Equal("LOCAL", env.Env);
        var cluster = await client.GetClusterNamespaceRoleUsers("LOCAL", "default", token);
        Assert.NotNull(cluster);
        Assert.Equal("default", cluster.Cluster);
    }

    [Fact]
    public async Task ChecksPermissionScopes()
    {
        var client = new OpenApiFactory(new() { PortalUrl = fixture.Server.PortalUrl, Token = "local-test-token" })
            .CreateAppClusterClient("SampleApp");
        var token = TestContext.Current.CancellationToken;
        var missing = "missing-" + Guid.NewGuid().ToString("N");
        Assert.True((await client.GetRootPermission("apollo", token))!.HasPermission);
        Assert.False((await client.GetRootPermission(missing, token))!.HasPermission);
        Assert.True((await client.GetAppPermission("CreateCluster", "apollo", token))!.HasPermission);
        Assert.True((await client.GetNamespacePermission("application", "ModifyNamespace", "apollo", token))!.HasPermission);
        Assert.False((await client.GetAppPermission("CreateCluster", missing, token))!.HasPermission);
        Assert.False((await client.GetNamespacePermission("application", "ModifyNamespace", missing, token))!.HasPermission);
        Assert.False((await client.GetEnvNamespacePermission("LOCAL", "application", "ModifyNamespace", missing, token))!.HasPermission);
        Assert.False((await client.GetClusterNamespacePermission("LOCAL", "default", "ModifyNamespace", missing, token))!.HasPermission);
    }
}
