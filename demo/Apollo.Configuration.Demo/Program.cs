using Apollo.Configuration.Demo;
using Apollo.TestServer;
using Com.Ctrip.Framework.Apollo.ConfigAdapter;
using Com.Ctrip.Framework.Apollo.Logging;

LogManager.UseConsoleLogging(Com.Ctrip.Framework.Apollo.Logging.LogLevel.Trace);

YamlConfigAdapter.Register();

await using var server = new ApolloTestServer();
await server.StartAsync();
Console.WriteLine($"Apollo Config: {server.ConfigServer}  Portal: {server.PortalUrl}");

using var demo = new ConfigurationDemo(server.ConfigServer);

Console.WriteLine("Apollo Config Demo. Please input key to get the value. Input quit to exit.");
while (true)
{
    Console.Write("> ");

    var input = Console.ReadLine();

    if (input == null) return;
    if (input.Length == 0) continue;

    input = input.Trim();

    if (input.Equals("quit", StringComparison.OrdinalIgnoreCase)) return;

    demo.GetConfig(input);
}
