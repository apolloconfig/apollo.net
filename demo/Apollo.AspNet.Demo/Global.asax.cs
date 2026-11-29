using Apollo.TestServer;
using Com.Ctrip.Framework.Apollo;
using Com.Ctrip.Framework.Apollo.ConfigAdapter;
using Microsoft.Extensions.Configuration;
using System;
using System.Web;

namespace Apollo.AspNet.Demo;

public class Global : HttpApplication
{
    private static ApolloTestServer? _server;
    private static string? _previousConfigServer;
    public static IConfiguration Configuration { get; private set; } = default!;

    protected void Application_Start(object sender, EventArgs e)
    {
        var server = new ApolloTestServer();
        _previousConfigServer = Environment.GetEnvironmentVariable("Apollo:ConfigServer");
        try
        {
            server.StartAsync().GetAwaiter().GetResult();
            Environment.SetEnvironmentVariable("Apollo:ConfigServer", server.ConfigServer);

            YamlConfigAdapter.Register();

            Configuration = new ConfigurationBuilder()
                .AddApollo(new ApolloOptions
                {
                    AppId = ApolloTestServer.AppId,
                    ConfigServer = new[] { server.ConfigServer }
                })
                .AddDefault()
                .Build();
            _server = server;
        }
        catch
        {
            Environment.SetEnvironmentVariable("Apollo:ConfigServer", _previousConfigServer);
            server.DisposeAsync().AsTask().GetAwaiter().GetResult();
            throw;
        }
    }

    protected void Application_End(object sender, EventArgs e)
    {
        _server?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        Environment.SetEnvironmentVariable("Apollo:ConfigServer", _previousConfigServer);
    }
}
