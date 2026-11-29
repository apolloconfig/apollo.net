using Apollo.TestServer;
using Com.Ctrip.Framework.Apollo.Util;
using Xunit;

namespace Apollo.ConfigurationManager.Tests;

[CollectionDefinition("Apollo", DisableParallelization = true)]
public class ApolloCollection : ICollectionFixture<ApolloFixture>;

public sealed class ApolloFixture : IAsyncLifetime
{
    private readonly ApolloTestServer _server = new();
    private string? _previousConfigServer;
    private System.Collections.Specialized.NameValueCollection? _previousAppSettings;

    public async ValueTask InitializeAsync()
    {
        try
        {
            await _server.StartAsync();
            _previousConfigServer = Environment.GetEnvironmentVariable("Apollo:ConfigServer");
            _previousAppSettings = ConfigUtil.AppSettings;
            Environment.SetEnvironmentVariable("Apollo:ConfigServer", _server.ConfigServer);
            ConfigUtil.AppSettings = null;
        }
        catch
        {
            await _server.DisposeAsync();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        Environment.SetEnvironmentVariable("Apollo:ConfigServer", _previousConfigServer);
        ConfigUtil.AppSettings = _previousAppSettings;
        await _server.DisposeAsync();
    }
}
