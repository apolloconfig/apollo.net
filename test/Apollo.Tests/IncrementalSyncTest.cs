using Com.Ctrip.Framework.Apollo;
using Com.Ctrip.Framework.Apollo.Core.Dto;
using Com.Ctrip.Framework.Apollo.Exceptions;
using Com.Ctrip.Framework.Apollo.Internals;
using Com.Ctrip.Framework.Apollo.Util.Http;
#if NET8_0_OR_GREATER
using Apollo.TestServer;
#endif
using Moq;
using Moq.Protected;
using System.Text.Json;
using Xunit;

namespace Apollo.Tests;

public class IncrementalSyncTest
{
    [Fact]
    public void NotificationDictionaryKeysPreserveCase()
    {
        var messages = new ApolloNotificationMessages
        {
            Details = new Dictionary<string, long> { ["SampleApp+default+application"] = 42 }
        };

        var json = JsonUtil.Serialize(messages);
        using var document = JsonDocument.Parse(json);
        var entry = Assert.Single(document.RootElement.GetProperty("details").EnumerateObject());

        Assert.Equal("SampleApp+default+application", entry.Name);
        Assert.Equal(42, entry.Value.GetInt64());
    }

    [Fact]
    public void MergeChangesWithoutMutatingPreviousSnapshot()
    {
        var previous = new ApolloConfig
        {
            Configurations = new Dictionary<string, string> { ["keep"] = "1", ["modify"] = "old", ["delete"] = "x" }
        };

        var result = new ApolloConfig
        {
            ConfigSyncType = "IncrementalSync",
            ConfigurationChanges =
            [
                new() { Key = "add", NewValue = "new", ConfigurationChangeType = "ADDED" },
                new() { Key = "modify", NewValue = "updated", ConfigurationChangeType = "MODIFIED" },
                new() { Key = "delete", ConfigurationChangeType = "DELETED" }
            ]
        };

        RemoteConfigRepository.ApplyConfiguration(result, previous);

        Assert.Equal("1", result.Configurations!["keep"]);
        Assert.Equal("new", result.Configurations["add"]);
        Assert.Equal("updated", result.Configurations["modify"]);
        Assert.False(result.Configurations.ContainsKey("delete"));
        Assert.Equal("old", previous.Configurations["modify"]);
        Assert.True(previous.Configurations.ContainsKey("delete"));
    }

    [Fact]
    public void InvalidIncrementalResponsesAreRejected()
    {
        var previous = new ApolloConfig { Configurations = new Dictionary<string, string> { ["a"] = "1" } };
        Assert.Throws<ApolloConfigException>(() => RemoteConfigRepository.ApplyConfiguration(
            new() { ConfigSyncType = "IncrementalSync", ConfigurationChanges = [] }, null));

        Assert.Throws<ApolloConfigException>(() => RemoteConfigRepository.ApplyConfiguration(
            new() { ConfigSyncType = "IncrementalSync" }, previous));

        Assert.Throws<ApolloConfigException>(() => RemoteConfigRepository.ApplyConfiguration(
            new() { ConfigSyncType = "FutureSync" }, previous));

        Assert.Throws<ApolloConfigException>(() => RemoteConfigRepository.ApplyConfiguration(
            new()
            {
                ConfigSyncType = "IncrementalSync",
                ConfigurationChanges = [new() { Key = "a", ConfigurationChangeType = "UNKNOWN" }]
            }, previous));

        Assert.Throws<ApolloConfigException>(() => RemoteConfigRepository.ApplyConfiguration(
            new()
            {
                ConfigSyncType = "IncrementalSync",
                ConfigurationChanges = [new() { Key = "a", ConfigurationChangeType = "MODIFIED" }]
            }, previous));

        Assert.Equal("1", previous.Configurations["a"]);
        Assert.Throws<ApolloConfigException>(() => RemoteConfigRepository.ApplyConfiguration(
            new() { Configurations = new Dictionary<string, string> { ["a"] = "1", ["A"] = "2" } }, null));
    }

    [Fact]
    public async Task ConcurrentRefreshesUseLatestReleaseKey()
    {
        var requests = new List<string>();
        var entered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var proceed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Returns((HttpRequestMessage request, CancellationToken token) => Respond(request, token));
        var options = new Mock<IApolloOptions>();
        options.SetupGet(o => o.AppId).Returns("app");
        options.SetupGet(o => o.Cluster).Returns("default");
        options.SetupGet(o => o.ConfigServer).Returns(["http://localhost:8080/"]);
        options.SetupGet(o => o.Timeout).Returns(5000);
        options.SetupGet(o => o.RefreshInterval).Returns(300000);
        options.SetupGet(o => o.HttpMessageHandler).Returns(handler.Object);
        using var http = new HttpUtil(options.Object);
        using var locator = new ConfigServiceLocator(http, options.Object);
        using var polling = new RemoteConfigLongPollService(locator, http, options.Object);
        using var repository = new RemoteConfigRepository("application", options.Object, http, locator, polling);

        await repository.Initialize();
        var service = new ServiceDto { HomepageUrl = "http://localhost:8080/" };
        var first = repository.OnLongPollNotified(service, new());
        await entered.Task;
        var second = repository.OnLongPollNotified(service, new());
        proceed.SetResult(true);
        await Task.WhenAll(first, second);
        Assert.Equal(3, requests.Count);
        Assert.Contains("releaseKey=v1", requests[1]);
        Assert.Contains("releaseKey=v2", requests[2]);
        Assert.Equal("two", repository.GetConfig().GetProperty("key"));

        async Task<HttpResponseMessage> Respond(HttpRequestMessage request, CancellationToken token)
        {
            if (request.RequestUri!.AbsolutePath == "/notifications/v2")
            {
                await Task.Delay(Timeout.Infinite, token);
                throw new InvalidOperationException();
            }

            requests.Add(request.RequestUri.Query);
            var count = requests.Count;
            if (count == 2)
            {
                entered.SetResult(true);
                await proceed.Task;
            }

            var json = count switch
            {
                1 => """{"releaseKey":"v1","configurations":{"key":"old"}}""",
                2 => """{"releaseKey":"v2","configSyncType":"IncrementalSync","configurationChanges":[{"key":"key","newValue":"one","configurationChangeType":"MODIFIED"}]}""",
                3 => """{"releaseKey":"v3","configSyncType":"IncrementalSync","configurationChanges":[{"key":"key","newValue":"two","configurationChangeType":"MODIFIED"}]}""",
                _ => throw new InvalidOperationException("Unexpected configuration request")
            };
            return new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }

    [Fact]
    public async Task FailedFallbackKeepsSnapshotAndReleaseKey()
    {
        var requests = new List<string>();
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Returns((HttpRequestMessage request, CancellationToken token) => Respond(request, token));
        var options = new Mock<IApolloOptions>();
        options.SetupGet(o => o.AppId).Returns("app");
        options.SetupGet(o => o.Cluster).Returns("default");
        options.SetupGet(o => o.ConfigServer).Returns(["http://localhost:8080/"]);
        options.SetupGet(o => o.Timeout).Returns(5000);
        options.SetupGet(o => o.RefreshInterval).Returns(300000);
        options.SetupGet(o => o.HttpMessageHandler).Returns(handler.Object);
        using var http = new HttpUtil(options.Object);
        using var locator = new ConfigServiceLocator(http, options.Object);
        using var polling = new RemoteConfigLongPollService(locator, http, options.Object);
        using var repository = new RemoteConfigRepository("application", options.Object, http, locator, polling);

        await repository.Initialize();
        var service = new ServiceDto { HomepageUrl = "http://localhost:8080/" };
        await repository.OnLongPollNotified(service, new());
        Assert.Equal("old", repository.GetConfig().GetProperty("key"));
        await repository.OnLongPollNotified(service, new());
        Assert.Equal("old", repository.GetConfig().GetProperty("key"));
        Assert.Contains("releaseKey=v1", requests[^1]);
        Assert.Contains(requests, query => !query.Contains("releaseKey") && query != requests[0]);

        async Task<HttpResponseMessage> Respond(HttpRequestMessage request, CancellationToken token)
        {
            if (request.RequestUri!.AbsolutePath == "/notifications/v2")
            {
                await Task.Delay(Timeout.Infinite, token);
                throw new InvalidOperationException();
            }

            requests.Add(request.RequestUri.Query);
            if (requests.Count > 7) return new(HttpStatusCode.NotModified);
            var json = requests.Count == 1
                ? """{"releaseKey":"v1","configurations":{"key":"old"}}"""
                : """{"releaseKey":"v2","configSyncType":"IncrementalSync","configurationChanges":[{"key":"key","configurationChangeType":"UNKNOWN"}]}""";
            return new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }

    [Fact]
    public async Task IncrementalResponseAndInvalidResponseFallbackPreserveConfiguration()
    {
        var requests = new List<string>();
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Returns((HttpRequestMessage request, CancellationToken token) => Respond(request, token));

        var options = new Mock<IApolloOptions>();
        options.SetupGet(o => o.AppId).Returns("app");
        options.SetupGet(o => o.Cluster).Returns("default");
        options.SetupGet(o => o.ConfigServer).Returns(["http://localhost:8080/"]);
        options.SetupGet(o => o.Timeout).Returns(5000);
        options.SetupGet(o => o.RefreshInterval).Returns(300000);
        options.SetupGet(o => o.HttpMessageHandler).Returns(handler.Object);

        using var http = new HttpUtil(options.Object);
        using var locator = new ConfigServiceLocator(http, options.Object);
        using var polling = new RemoteConfigLongPollService(locator, http, options.Object);
        using var repository = new RemoteConfigRepository("application", options.Object, http, locator, polling);

        await repository.Initialize();
        Assert.Equal("old", repository.GetConfig().GetProperty("key"));

        var service = new ServiceDto { HomepageUrl = "http://localhost:8080/" };
        await repository.OnLongPollNotified(service, new());
        Assert.Equal("new", repository.GetConfig().GetProperty("key"));
        Assert.Equal("value", repository.GetConfig().GetProperty("added"));

        await repository.OnLongPollNotified(service, new());
        Assert.Equal("full", repository.GetConfig().GetProperty("key"));
        Assert.Null(repository.GetConfig().GetProperty("added"));
        Assert.Equal(4, requests.Count);
        Assert.Contains("releaseKey=v1", requests[1]);
        Assert.Contains("releaseKey=v2", requests[2]);
        Assert.DoesNotContain("releaseKey", requests[3]);

        async Task<HttpResponseMessage> Respond(HttpRequestMessage request, CancellationToken token)
        {
            if (request.RequestUri!.AbsolutePath == "/notifications/v2")
            {
                await Task.Delay(Timeout.Infinite, token);
                throw new InvalidOperationException();
            }

            requests.Add(request.RequestUri.Query);
            var json = requests.Count switch
            {
                1 => """{"releaseKey":"v1","configurations":{"key":"old"}}""",
                2 =>
                    """{"releaseKey":"v2","configSyncType":"IncrementalSync","configurationChanges":[{"key":"key","newValue":"new","configurationChangeType":"MODIFIED"},{"key":"added","newValue":"value","configurationChangeType":"ADDED"}]}""",
                3 =>
                    """{"releaseKey":"v3","configSyncType":"IncrementalSync","configurationChanges":[{"key":"key","configurationChangeType":"UNKNOWN"}]}""",
                4 => """{"releaseKey":"v3","configurations":{"key":"full"}}""",
                _ => throw new InvalidOperationException("Unexpected configuration request")
            };

            return new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }

#if NET8_0_OR_GREATER
    [Fact]
    public async Task ApolloServerReturnsIncrementalChanges()
    {
        await using var server = new ApolloTestServer(incrementalSync: true);
        await server.StartAsync();

        using var handler = new CaptureConfigHandler();
        var options = new Mock<IApolloOptions>();
        options.SetupGet(o => o.AppId).Returns(ApolloTestServer.AppId);
        options.SetupGet(o => o.Cluster).Returns("default");
        options.SetupGet(o => o.ConfigServer).Returns([server.ConfigServer]);
        options.SetupGet(o => o.Timeout).Returns(5000);
        options.SetupGet(o => o.RefreshInterval).Returns(300000);
        options.SetupGet(o => o.HttpMessageHandler).Returns(handler);

        using var http = new HttpUtil(options.Object);
        using var locator = new ConfigServiceLocator(http, options.Object);
        using var polling = new RemoteConfigLongPollService(locator, http, options.Object);
        using var repository = new RemoteConfigRepository("application", options.Object, http, locator, polling);
        await repository.Initialize();
        Assert.Equal("100", repository.GetConfig().GetProperty("MaxValue"));

        using var portal = new HttpClient { BaseAddress = server.PortalUrl };
        portal.DefaultRequestHeaders.Add("Authorization", ApolloTestServer.Token);
        const string path = "openapi/v1/envs/LOCAL/apps/SampleApp/clusters/default/namespaces/application";
        using (var update = await portal.PutAsync(path + "/items/MaxValue",
                   Json(
                       """{"key":"MaxValue","value":"200","dataChangeCreatedBy":"apollo","dataChangeLastModifiedBy":"apollo"}"""),
                   TestContext.Current.CancellationToken))
            update.EnsureSuccessStatusCode();

        using (var create = await portal.PostAsync(path + "/items",
                   Json("""{"key":"incremental-test","value":"created","dataChangeCreatedBy":"apollo"}"""),
                   TestContext.Current.CancellationToken))
            create.EnsureSuccessStatusCode();

        using (var delete = await portal.DeleteAsync(path + "/items/map%3Adefg?operator=apollo",
                   TestContext.Current.CancellationToken))
            delete.EnsureSuccessStatusCode();

        using (var publish = await portal.PostAsync(path + "/releases",
                   Json("""{"releaseTitle":"incremental-test","releasedBy":"apollo"}"""),
                   TestContext.Current.CancellationToken))
            publish.EnsureSuccessStatusCode();

        await repository.OnLongPollNotified(new ServiceDto { HomepageUrl = server.ConfigServer }, new());

        using var response = JsonDocument.Parse(handler.LastConfigResponse!);
        Assert.Equal("IncrementalSync", response.RootElement.GetProperty("configSyncType").GetString());
        var changes = response.RootElement.GetProperty("configurationChanges").EnumerateArray().ToArray();
        Assert.Contains(changes, c => c.GetProperty("key").GetString() == "incremental-test" &&
                                      c.GetProperty("configurationChangeType").GetString() == "ADDED");
        Assert.Contains(changes, c => c.GetProperty("key").GetString() == "MaxValue" &&
                                      c.GetProperty("configurationChangeType").GetString() == "MODIFIED");
        Assert.Contains(changes, c => c.GetProperty("key").GetString() == "map:defg" &&
                                      c.GetProperty("configurationChangeType").GetString() == "DELETED");
        Assert.Equal("200", repository.GetConfig().GetProperty("MaxValue"));
        Assert.Equal("created", repository.GetConfig().GetProperty("incremental-test"));
        Assert.Null(repository.GetConfig().GetProperty("map:defg"));
        Assert.Equal("00:00:30", repository.GetConfig().GetProperty("Timeout"));

        static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");
    }

    private sealed class CaptureConfigHandler : HttpMessageHandler
    {
        private readonly HttpMessageInvoker _client = new(new HttpClientHandler());

        public string? LastConfigResponse { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            if (request.RequestUri!.AbsolutePath == "/notifications/v2")
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
                throw new InvalidOperationException();
            }

            var response = await _client.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.OK)
                LastConfigResponse = await response.Content.ReadAsStringAsync(cancellationToken);

            return response;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _client.Dispose();
            base.Dispose(disposing);
        }
    }
#endif
}
