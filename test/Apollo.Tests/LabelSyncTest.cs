using Com.Ctrip.Framework.Apollo;
using Com.Ctrip.Framework.Apollo.Core.Dto;
using Com.Ctrip.Framework.Apollo.ConfigAdapter;
using Com.Ctrip.Framework.Apollo.Internals;
using Com.Ctrip.Framework.Apollo.Util.Http;
using Moq;
using Moq.Protected;
using Xunit;
#if NET8_0_OR_GREATER
using Apollo.TestServer;
#endif

namespace Apollo.Tests;

public class LabelSyncTest
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("canary &/+")]
    public async Task LabelIsSentOnInitialRefreshAndFullFallback(string? label)
    {
        var requests = new List<Uri>();
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Returns((HttpRequestMessage request, CancellationToken token) => Respond(request, token));
        var options = new Mock<IApolloOptions>();
        options.As<IApolloLabelOptions>().SetupGet(o => o.Label).Returns(label);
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
        await repository.OnLongPollNotified(new ServiceDto { HomepageUrl = "http://localhost:8080/" }, new());
        Assert.Equal(3, requests.Count);
        foreach (var request in requests)
        {
            var parameter = request.Query.TrimStart('?').Split('&').SingleOrDefault(part => part.StartsWith("label="));
            Assert.Equal(string.IsNullOrEmpty(label) ? null : label, parameter == null ? null : WebUtility.UrlDecode(parameter.Substring(6)));
        }
        Assert.Contains("releaseKey=v1", requests[1].Query);
        Assert.DoesNotContain("releaseKey", requests[2].Query);
        Assert.Equal("full", repository.GetConfig().GetProperty("key"));

        async Task<HttpResponseMessage> Respond(HttpRequestMessage request, CancellationToken token)
        {
            if (request.RequestUri!.AbsolutePath == "/notifications/v2")
            {
                await Task.Delay(Timeout.Infinite, token);
                throw new InvalidOperationException();
            }
            requests.Add(request.RequestUri);
            var json = requests.Count switch
            {
                1 => """{"releaseKey":"v1","configurations":{"key":"old"}}""",
                2 => """{"releaseKey":"v2","configSyncType":"IncrementalSync","configurationChanges":[{"key":"key","configurationChangeType":"UNKNOWN"}]}""",
                3 => """{"releaseKey":"v2","configurations":{"key":"full"}}""",
                _ => throw new InvalidOperationException()
            };
            return new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }

#if NET8_0_OR_GREATER
    [Fact]
    public async Task LabelSelectsGrayReleaseOnApolloServer()
    {
        await using var server = new ApolloTestServer();
        await server.StartAsync();
        Assert.Equal("777", await ReadValue("canary &/+"));
        Assert.Equal("100", await ReadValue("other"));
        Assert.Equal("100", await ReadValue(null));
        Assert.Equal("canary", await ReadJsonMode("canary &/+"));
        Assert.Equal("normal", await ReadJsonMode(null));

        async Task<string?> ReadValue(string? label)
        {
            var options = new Mock<IApolloOptions>();
            options.As<IApolloLabelOptions>().SetupGet(o => o.Label).Returns(label);
            options.SetupGet(o => o.AppId).Returns(ApolloTestServer.AppId);
            options.SetupGet(o => o.Cluster).Returns("default");
            options.SetupGet(o => o.ConfigServer).Returns([server.ConfigServer]);
            options.SetupGet(o => o.Timeout).Returns(5000);
            options.SetupGet(o => o.RefreshInterval).Returns(300000);
            using var handler = new HttpClientHandler();
            options.SetupGet(o => o.HttpMessageHandler).Returns(handler);
            using var http = new HttpUtil(options.Object);
            using var locator = new ConfigServiceLocator(http, options.Object);
            using var polling = new RemoteConfigLongPollService(locator, http, options.Object);
            using var repository = new RemoteConfigRepository("application", options.Object, http, locator, polling);
            await repository.Initialize();
            return repository.GetConfig().GetProperty("MaxValue");
        }

        async Task<string?> ReadJsonMode(string? label)
        {
            var options = new Mock<IApolloOptions>();
            options.As<IApolloLabelOptions>().SetupGet(o => o.Label).Returns(label);
            options.SetupGet(o => o.AppId).Returns(ApolloTestServer.AppId);
            options.SetupGet(o => o.Cluster).Returns("default");
            options.SetupGet(o => o.ConfigServer).Returns([server.ConfigServer]);
            options.SetupGet(o => o.Timeout).Returns(5000);
            options.SetupGet(o => o.RefreshInterval).Returns(300000);
            using var handler = new HttpClientHandler();
            options.SetupGet(o => o.HttpMessageHandler).Returns(handler);
            using var http = new HttpUtil(options.Object);
            using var locator = new ConfigServiceLocator(http, options.Object);
            using var polling = new RemoteConfigLongPollService(locator, http, options.Object);
            using var repository = new RemoteConfigRepository("settings.json", options.Object, http, locator, polling);
            await repository.Initialize();
            var content = repository.GetConfig().GetProperty("content");
            Assert.NotNull(content);
            return new JsonConfigAdapter().GetProperties(content).GetProperty("feature:mode");
        }
    }
#endif
}
