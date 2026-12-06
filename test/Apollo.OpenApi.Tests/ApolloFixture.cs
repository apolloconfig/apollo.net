using Apollo.TestServer;
using Xunit;

namespace Apollo.OpenApi.Tests;

[CollectionDefinition("Apollo", DisableParallelization = true)]
public class ApolloCollection : ICollectionFixture<ApolloFixture>;

public sealed class ApolloFixture : IAsyncLifetime
{
    public ApolloTestServer Server { get; } = new();

    public async ValueTask InitializeAsync()
    {
        try { await Server.StartAsync(); }
        catch
        {
            await Server.DisposeAsync();
            throw;
        }
    }

    public ValueTask DisposeAsync() => Server.DisposeAsync();
}
