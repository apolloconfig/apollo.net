#if NET8_0_OR_GREATER
using Apollo.TestServer;
using Com.Ctrip.Framework.Apollo;
using Com.Ctrip.Framework.Apollo.Exceptions;
using Com.Ctrip.Framework.Apollo.Util.Http;
using Moq;
using Xunit;

namespace Apollo.Tests;

public class AccessKeyCompatibilityTest
{
    [Fact]
    public async Task Apollo3RequiresAndAcceptsSignedRequests()
    {
        await using var server = new ApolloTestServer(requireAccessKey: true);
        await server.StartAsync();
        using var handler = new HttpClientHandler();
        var options = new Mock<IApolloOptions>();
        options.SetupGet(o => o.AppId).Returns(ApolloTestServer.AppId);
        options.SetupGet(o => o.Timeout).Returns(5000);
        options.SetupGet(o => o.HttpMessageHandler).Returns(handler);
        using var http = new HttpUtil(options.Object);
        var url = new Uri(server.ConfigServer + "configs/SampleApp/default/application?label=canary%20%26%2F%2B");
        var unauthenticated = await Assert.ThrowsAsync<ApolloConfigStatusCodeException>(
            () => http.DoGetAsync<object>(url, TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.Unauthorized, unauthenticated.StatusCode);

        options.SetupGet(o => o.Secret).Returns("wrong-key");
        var rejected = await Assert.ThrowsAsync<ApolloConfigStatusCodeException>(
            () => http.DoGetAsync<object>(url, TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);

        options.SetupGet(o => o.Secret).Returns("local-fixture-key");
        var accepted = await http.DoGetAsync<Com.Ctrip.Framework.Apollo.Core.Dto.ApolloConfig>(url, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        Assert.Equal("777", accepted.Body!.Configurations!["MaxValue"]);
    }
}
#endif
