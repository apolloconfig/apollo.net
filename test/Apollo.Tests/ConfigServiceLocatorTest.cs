using Com.Ctrip.Framework.Apollo;
using Com.Ctrip.Framework.Apollo.Internals;
using Moq;
using Moq.Protected;
using Xunit;

namespace Apollo.Tests;

public class ConfigServiceLocatorTest
{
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
