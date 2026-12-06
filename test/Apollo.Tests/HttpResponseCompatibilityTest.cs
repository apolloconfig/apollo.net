using Com.Ctrip.Framework.Apollo;
using Com.Ctrip.Framework.Apollo.Exceptions;
using Com.Ctrip.Framework.Apollo.Util.Http;
using Moq;
using Moq.Protected;
using Xunit;

namespace Apollo.Tests;

public class HttpResponseCompatibilityTest
{
    [Fact]
    public async Task EmptyOkResponseThrowsApolloConfigException()
    {
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK));
        var options = new Mock<IApolloOptions>();
        options.SetupGet(option => option.Timeout).Returns(5000);
        options.SetupGet(option => option.HttpMessageHandler).Returns(handler.Object);
        using var http = new HttpUtil(options.Object);

        var exception = await Assert.ThrowsAsync<ApolloConfigException>(() =>
            http.DoGetAsync<object>(new Uri("http://localhost/configs"), TestContext.Current.CancellationToken));

        Assert.Contains("Response content type is not json", exception.Message);
    }
}
