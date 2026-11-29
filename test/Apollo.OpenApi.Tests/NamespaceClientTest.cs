using Com.Ctrip.Framework.Apollo.OpenApi;
using Com.Ctrip.Framework.Apollo.OpenApi.Model;
using Xunit;

namespace Apollo.OpenApi.Tests;

public class NamespaceClientTest(ITestOutputHelper output, ApolloFixture fixture) : BaseTest(output, fixture)
{
    [Fact]
    public async Task GetInfo()
    {
        var client = CreateNamespaceClient();

        var result = await client.GetNamespaceInfo(TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(client.AppId, result!.AppId);
        Assert.Equal(client.Cluster, result.ClusterName);
        Assert.Equal(client.Namespace, result.NamespaceName);
    }

    [Fact]
    public Task GetLock() => CreateNamespaceClient().GetNamespaceLock(TestContext.Current.CancellationToken);

    [Fact]
    public async Task BatchItems()
    {
        var client = CreateNamespaceClient();
        var key1 = Guid.NewGuid().ToString("N");
        var key2 = Guid.NewGuid().ToString("N");
        try
        {
            await client.BatchCreateItems(
                [new() { Key = key1, Value = "1", Type = 1 }, new() { Key = key2, Value = "2", Type = 1 }],
                "apollo", TestContext.Current.CancellationToken);
            Assert.Equal("1", (await client.GetItem(key1, TestContext.Current.CancellationToken))!.Value);
            await client.BatchUpdateItems(
                [new() { Key = key1, Value = "10" }, new() { Key = key2, Value = "20" }],
                "apollo", TestContext.Current.CancellationToken);
            var item = await client.GetItem(key1, TestContext.Current.CancellationToken);
            Assert.NotNull(item);
            Assert.Equal("10", item.Value);
            Assert.Equal(1, item.Type);
            Assert.Equal("20", (await client.GetItem(key2, TestContext.Current.CancellationToken))!.Value);
            await client.BatchDeleteItems([key1, key2], "apollo", TestContext.Current.CancellationToken);
            Assert.Null(await client.GetItem(key1, TestContext.Current.CancellationToken));
            Assert.Null(await client.GetItem(key2, TestContext.Current.CancellationToken));
        }
        finally
        {
            await client.RemoveItem(key1, "apollo", TestContext.Current.CancellationToken);
            await client.RemoveItem(key2, "apollo", TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task BatchItemsRejectInvalidRequests()
    {
        var client = CreateNamespaceClient();
        Assert.Throws<ArgumentException>(() => { _ = client.BatchDeleteItems([], "apollo", TestContext.Current.CancellationToken); });
        var exception = await Assert.ThrowsAsync<ApolloOpenApiException>(() =>
            client.BatchCreateItems([new() { Key = "", Value = "value" }], "apollo", TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.BadRequest, exception.Status);
    }

    [Fact]
    public async Task ItemTypeRoundTripsAndOmittedTypeIsPreserved()
    {
        var client = CreateNamespaceClient();
        var key = Guid.NewGuid().ToString("N");
        try
        {
            var item = await client.CreateItem(new()
            {
                Key = key, Value = "42", Type = 1, DataChangeCreatedBy = "apollo"
            }, TestContext.Current.CancellationToken);
            Assert.NotNull(item);
            Assert.Equal(1, item.Type);
            item.Value = "43";
            item.Type = null;
            item.DataChangeLastModifiedBy = "apollo";
            await client.UpdateItem(item, TestContext.Current.CancellationToken);
            item = await client.GetItem(key, TestContext.Current.CancellationToken);
            Assert.NotNull(item);
            Assert.Equal(1, item.Type);
            Assert.Equal("43", item.Value);
            item.Type = 2;
            item.Value = "true";
            await client.UpdateItem(item, TestContext.Current.CancellationToken);
            item = await client.GetItem(key, TestContext.Current.CancellationToken);
            Assert.NotNull(item);
            Assert.Equal(2, item.Type);
        }
        finally
        {
            await client.RemoveItem(key, "apollo", TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task ItemTest()
    {
        var client = CreateNamespaceClient();
        var key = Guid.NewGuid().ToString("N");
        var value1 = Guid.NewGuid().ToString("N");
        var value2 = Guid.NewGuid().ToString("N");

        Assert.Null(await client.GetItem(key, TestContext.Current.CancellationToken));
        Assert.False(await client.RemoveItem(key, "apollo", TestContext.Current.CancellationToken));

        try
        {
            var item = await client.CreateItem(new()
            {
                Key = key,
                Value = value1,
                DataChangeCreatedBy = "apollo"
            }, TestContext.Current.CancellationToken);

            Assert.NotNull(item);
            Assert.NotNull(item.DataChangeLastModifiedTime);
            Assert.NotNull(item.DataChangeCreatedBy);
            Assert.Equal(value1, item.Value);

            item.Value = value2;
            var updated = await client.CreateOrUpdateItem(item, TestContext.Current.CancellationToken);
            Assert.NotNull(updated);
            Assert.Equal(value2, updated.Value);

            var item2 = await client.GetItem(key, TestContext.Current.CancellationToken);

            Assert.NotNull(item2);
            Assert.Equal(value2, item2!.Value);

            item2.Value = value1;
            item2.DataChangeLastModifiedBy = item2.DataChangeCreatedBy;

            await client.UpdateItem(item2, TestContext.Current.CancellationToken);

            item2 = await client.GetItem(key, TestContext.Current.CancellationToken);

            Assert.NotNull(item2);
            Assert.Equal(value1, item2.Value);
        }
        finally
        {
            await client.RemoveItem(key, "apollo", TestContext.Current.CancellationToken);
        }

        key = Guid.NewGuid().ToString("N");
        try
        {
            var item = await client.CreateOrUpdateItem(new()
            {
                Key = key,
                Value = value1,
                DataChangeCreatedBy = "apollo"
            }, TestContext.Current.CancellationToken);

            Assert.NotNull(item);
            Assert.NotNull(item!.DataChangeLastModifiedTime);
            Assert.NotNull(item.DataChangeCreatedBy);
            Assert.Equal(value1, item.Value);

            var item2 = await client.GetItem(key, TestContext.Current.CancellationToken);

            Assert.NotNull(item2);
            Assert.Equal(value1, item2!.Value);
        }
        finally
        {
            await client.RemoveItem(key, "apollo", TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task ReleaseTest()
    {
        var client = CreateNamespaceClient();

        var release = new NamespaceRelease
        {
            ReleasedBy = "apollo",
            ReleaseComment = "test",
            ReleaseTitle = $"{DateTime.Now:yyyyMMddHHmmss}-release"
        };

        var result = await client.Publish(release, TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(client.AppId, result.AppId);
        Assert.Equal(client.Cluster, result.ClusterName);
        Assert.Equal(client.Namespace, result.NamespaceName);
        Assert.Equal(release.ReleaseComment, result.Comment);
        Assert.NotNull(result.Configurations);
        Assert.NotEmpty(result.Configurations!);

        var latestActiveRelease = await client.GetLatestActiveRelease(TestContext.Current.CancellationToken);

        Assert.NotNull(latestActiveRelease);

        await client.Rollback("apollo", latestActiveRelease.Id, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task ItemsTest()
    {
        var client = CreateNamespaceClient();

        var result = await client.GetItems(cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.Total > 0);

        Assert.NotNull(result.Content);
    }
}
