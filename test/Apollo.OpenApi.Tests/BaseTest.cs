using Com.Ctrip.Framework.Apollo.OpenApi;
using Apollo.TestServer;
using System.Text.Json;
using Xunit;

namespace Apollo.OpenApi.Tests;

[Collection("Apollo")]
public abstract class BaseTest(ITestOutputHelper output, ApolloFixture fixture)
{
    public IOpenApiFactory Factory { get; } = new OpenApiFactory(new()
    {
        PortalUrl = fixture.Server.PortalUrl,
        Token = ApolloTestServer.Token
    });

    public static readonly IReadOnlyList<string> AppIds = [ApolloTestServer.AppId];

    public static string Env => "LOCAL";

    public IAppClusterClient CreateAppClusterClient() => Factory.CreateAppClusterClient(AppIds[0]);

    public INamespaceClient CreateNamespaceClient() => Factory.CreateNamespaceClient(AppIds[0], Env);

    protected void Dump(object? obj) => output.WriteLine(JsonSerializer.Serialize(obj, new JsonSerializerOptions { WriteIndented = true }));
}
