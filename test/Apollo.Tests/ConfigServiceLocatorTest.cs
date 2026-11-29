using Com.Ctrip.Framework.Apollo;
using Com.Ctrip.Framework.Apollo.Internals;
using Moq;
using Moq.Protected;
using Xunit;
#if NET8_0_OR_GREATER
using Apollo.TestServer;
#endif

namespace Apollo.Tests;

public class ConfigServiceLocatorTest
{
#if NET8_0_OR_GREATER
    [Fact]
    public async Task DiscoversConfigServiceFromApollo3()
    {
        await using var server = new ApolloTestServer();
        await server.StartAsync();
        using var handler = new HttpClientHandler();
        var options = new Mock<IApolloOptions>();
        options.SetupGet(o => o.AppId).Returns(ApolloTestServer.AppId);
        options.SetupGet(o => o.MetaServer).Returns(server.ConfigServer);
        options.SetupGet(o => o.Timeout).Returns(5000);
        options.SetupGet(o => o.RefreshInterval).Returns(300000);
        options.SetupGet(o => o.HttpMessageHandler).Returns(handler);
        using var http = new Com.Ctrip.Framework.Apollo.Util.Http.HttpUtil(options.Object);
        using var locator = new ConfigServiceLocator(http, options.Object);

        var services = await locator.GetConfigServices();
        Assert.NotEmpty(services);
        Assert.All(services, service =>
        {
            Assert.True(Uri.TryCreate(service.HomepageUrl, UriKind.Absolute, out var address));
            Assert.Equal("http", address.Scheme);
            Assert.Equal("apollo-configservice", service.AppName);
        });
    }
#endif

    [Fact]
    public async Task MetaServerTest()
    {
        const string metaServer = "http://localhost:8080/";
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.Is<HttpRequestMessage>(request =>
                    request.RequestUri != null &&
                    request.RequestUri.AbsolutePath == "/services/config" &&
                    request.RequestUri.Query.Contains("appId=apollo.net")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(() => new(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    "[{\"appName\":\"apollo-configservice\",\"homepageUrl\":\"http://localhost:8080/\"}]",
                    Encoding.UTF8, "application/json")
            });

        var moq = new Mock<IApolloOptions>();
        moq.SetupGet(o => o.AppId).Returns("apollo.net");
        moq.SetupGet(o => o.MetaServer).Returns(metaServer);
        moq.SetupGet(o => o.ConfigServer).Returns([]);
        moq.SetupGet(o => o.Timeout).Returns(5000);
        moq.SetupGet(o => o.RefreshInterval).Returns(300000);
        moq.SetupGet(o => o.HttpMessageHandler).Returns(handler.Object);

        var options = moq.Object;

        using var locator = new ConfigServiceLocator(new(options), options);

        var services = await locator.GetConfigServices();

        Assert.Single(services);
        Assert.Equal(options.MetaServer, services[0].HomepageUrl);
    }

    [Fact]
    public async Task ConfigServerTest()
    {
        var moq = new Mock<IApolloOptions>();
        moq.SetupGet(o => o.ConfigServer).Returns(["http://localhost:8080/"]);

        var options = moq.Object;

        using var locator = new ConfigServiceLocator(new(options), options);

        var services = await locator.GetConfigServices();

        Assert.Single(services);
        Assert.Equal(options.ConfigServer?.FirstOrDefault(), services[0].HomepageUrl);
    }
}
