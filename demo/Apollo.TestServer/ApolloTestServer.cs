using System.Reflection;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Networks;
using Testcontainers.MySql;

namespace Apollo.TestServer;

public sealed class ApolloTestServer : IAsyncDisposable
{
    public const string AppId = "SampleApp";
    public const string Token = "local-test-token";
    private readonly INetwork _network;
    private readonly MySqlContainer _database;
    private readonly IContainer _apollo;

    public ApolloTestServer(bool fixedPorts = false, bool incrementalSync = false, bool requireAccessKey = false)
    {
        _network = new NetworkBuilder().Build();
        var database = new MySqlBuilder("mysql:8.0.36")
            .WithNetwork(_network)
            .WithNetworkAliases("apollo-db")
            .WithEnvironment("TZ", "Asia/Shanghai")
            .WithUsername("apollo")
            .WithPassword("apollo")
            .WithResourceMapping(Resource("01-apolloconfigdb.sql"), FilePath.Of("/docker-entrypoint-initdb.d/01-apolloconfigdb.sql"))
            .WithResourceMapping(Resource("02-apolloportaldb.sql"), FilePath.Of("/docker-entrypoint-initdb.d/02-apolloportaldb.sql"))
            .WithResourceMapping(Resource("03-fixture.sql"), FilePath.Of("/docker-entrypoint-initdb.d/03-fixture.sql"));

        if (incrementalSync)
            database = database.WithResourceMapping(
                System.Text.Encoding.UTF8.GetBytes("UPDATE ApolloConfigDB.ServerConfig SET `Value` = 'true' WHERE `Key` = 'config-service.incremental.change.enabled';"),
                FilePath.Of("/docker-entrypoint-initdb.d/04-incremental.sql"));

        if (requireAccessKey)
            database = database.WithResourceMapping(
                System.Text.Encoding.UTF8.GetBytes("INSERT INTO ApolloConfigDB.AccessKey (AppId, Secret, Mode, IsEnabled) VALUES ('SampleApp', 'local-fixture-key', 0, 1);"),
                FilePath.Of("/docker-entrypoint-initdb.d/05-access-key.sql"));

        _database = database.Build();

        _apollo = new ContainerBuilder("nobodyiam/apollo-quick-start:3.0.0")
            .WithNetwork(_network)
            .WithEnvironment("APOLLO_CONFIG_DB_USERNAME", "root")
            .WithEnvironment("APOLLO_CONFIG_DB_PASSWORD", "apollo")
            .WithEnvironment("APOLLO_PORTAL_DB_USERNAME", "root")
            .WithEnvironment("APOLLO_PORTAL_DB_PASSWORD", "apollo")
            .WithPortBinding(8080, !fixedPorts)
            .WithPortBinding(8070, !fixedPorts)
            .WithWaitStrategy(Wait.ForUnixContainer()
                .UntilHttpRequestIsSucceeded(request => request.ForPort(8070).ForPath("/"))
                .UntilHttpRequestIsSucceeded(request => request.ForPort(8080).ForPath("/services/config?appId=SampleApp")))
            .Build();
    }

    public string ConfigServer => $"http://{_apollo.Hostname}:{_apollo.GetMappedPublicPort(8080)}/";
    public Uri PortalUrl => new($"http://{_apollo.Hostname}:{_apollo.GetMappedPublicPort(8070)}/");

    public async Task StartAsync()
    {
        await _network.CreateAsync().ConfigureAwait(false);
        await _database.StartAsync().ConfigureAwait(false);
        await _apollo.StartAsync().ConfigureAwait(false);
        using var client = new HttpClient { BaseAddress = PortalUrl, Timeout = TimeSpan.FromSeconds(5) };
        client.DefaultRequestHeaders.Add("Authorization", Token);
        var deadline = DateTime.UtcNow.AddMinutes(2);
        string? lastError = null;
        do
        {
            using var response = await client.GetAsync("openapi/v1/envs/LOCAL/apps/SampleApp/clusters/default").ConfigureAwait(false);
            if (response.IsSuccessStatusCode) return;
            lastError = $"{response.StatusCode}: {await response.Content.ReadAsStringAsync().ConfigureAwait(false)}";
            await Task.Delay(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
        } while (DateTime.UtcNow < deadline);
        throw new InvalidOperationException($"Apollo OpenAPI did not become ready: {lastError}");
    }

    public async ValueTask DisposeAsync()
    {
        await _apollo.DisposeAsync().ConfigureAwait(false);
        await _database.DisposeAsync().ConfigureAwait(false);
        await _network.DisposeAsync().ConfigureAwait(false);
    }

    private static byte[] Resource(string name)
    {
        using var stream = typeof(ApolloTestServer).GetTypeInfo().Assembly.GetManifestResourceStream("Apollo.TestServer.Sql." + name)
            ?? throw new InvalidOperationException($"Missing SQL resource {name}");
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }
}
