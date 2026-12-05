using Apollo.TestServer;
using Com.Ctrip.Framework.Apollo.ConfigAdapter;

await using var server = new ApolloTestServer();
await server.StartAsync();
Console.WriteLine($"Apollo Config: {server.ConfigServer}  Portal: {server.PortalUrl}");

YamlConfigAdapter.Register();

var builder = WebApplication.CreateBuilder(args);

builder.Host.AddApollo(options =>
{
    options.AppId = ApolloTestServer.AppId;
    options.ConfigServer = [server.ConfigServer];
    options.Namespaces = ["application"];
});

await using var app = builder.Build();

app.UseDeveloperExceptionPage();

app.Run(context =>
{
    context.Response.StatusCode = 404;

    string? key = context.Request.Query["key"];
    if (string.IsNullOrWhiteSpace(key)) return Task.CompletedTask;

    var value = context.RequestServices.GetRequiredService<IConfiguration>()[key];
    if (value == null) return Task.CompletedTask;

    context.Response.StatusCode = 200;

    context.Response.Headers.ContentType = "text/html; charset=utf-8";

    return context.Response.WriteAsync(value);
});

await app.RunAsync();
