using Apollo.TestServer;

await using var server = new ApolloTestServer(fixedPorts: true);
await server.StartAsync();
Console.WriteLine($"Apollo Config: {server.ConfigServer}");
Console.WriteLine($"Apollo Portal: {server.PortalUrl}");
Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
