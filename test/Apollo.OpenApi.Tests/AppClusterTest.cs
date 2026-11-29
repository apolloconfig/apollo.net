using Com.Ctrip.Framework.Apollo.Core;
using Com.Ctrip.Framework.Apollo.OpenApi;
using Com.Ctrip.Framework.Apollo.OpenApi.Model;
using Xunit;

namespace Apollo.OpenApi.Tests;

public class AppClusterTest(ITestOutputHelper output, ApolloFixture fixture) : BaseTest(output, fixture)
{
    [Fact]
    public async Task GetEnvClusterInfo()
    {
        var result = await CreateAppClusterClient().GetEnvClusterInfo(TestContext.Current.CancellationToken);

        Dump(result);

        Assert.NotNull(result);

        var @default = result.FirstOrDefault(ec => ec is { Env: "LOCAL" });

        Assert.NotNull(@default);

        Assert.NotNull(@default.Clusters);

        Assert.Contains(ConfigConsts.ClusterNameDefault, @default.Clusters);
    }

    [Fact]
    public async Task GetCluster()
    {
        var result = await CreateAppClusterClient().GetCluster("LOCAL", cancellationToken: TestContext.Current.CancellationToken);

        Dump(result);

        Assert.NotNull(result);

        Assert.Equal(AppIds[0], result!.AppId);
    }

    [Fact]
    public async Task GetAppInfo()
    {
        var result = await CreateAppClusterClient().GetAppInfo(TestContext.Current.CancellationToken);

        Dump(result);

        Assert.NotNull(result);

        Assert.Equal(AppIds[0], result!.AppId);
    }

    [Fact]
    public async Task GetAppsInfo()
    {
        var result = await CreateAppClusterClient().GetAppsInfo(cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.NotEmpty(result); result = await CreateAppClusterClient().GetAppsInfo(AppIds, TestContext.Current.CancellationToken);

        Dump(result);

        Assert.NotNull(result);
        Assert.Single(result!);
    }

    [Fact]
    public async Task GetNamespaces()
    {
        var result = await CreateAppClusterClient().GetNamespaces(Env, cancellationToken: TestContext.Current.CancellationToken);

        Dump(result);

        Assert.NotNull(result);
        Assert.Contains(result, ns => ns is { NamespaceName: ConfigConsts.NamespaceApplication });
        Assert.NotEmpty(result.FirstOrDefault(ns => ns is { NamespaceName: ConfigConsts.NamespaceApplication })?.Items ?? []);
    }
}
