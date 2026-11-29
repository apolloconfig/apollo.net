using Com.Ctrip.Framework.Apollo;
using Com.Ctrip.Framework.Apollo.Internals;
using Xunit;

namespace Apollo.ConfigurationManager.Tests;

public class ConfigExtensionsTest
{
    private class FakeConfig(IReadOnlyDictionary<string, string> data) : IConfig
    {
        public event Action<IConfig>? ConfigChanged = default;

        public IEnumerable<string> GetPropertyNames() => data.Keys;

        public bool TryGetProperty(string key, [NotNullWhen(true)] out string? value) => data.TryGetValue(key, out value);
    }

    [Fact]
    public void GetChildren()
    {
        var config = new TestConfig(Create("a:B", "1"), Create("A:c", "2"), Create("A:C:d", "4"), Create("b", "3"));

        Assert.Equal(["a", "b"], config.GetChildren("").Select(x => x.Name));
        Assert.Equal(["B", "c"], config.GetChildren("a").Select(x => x.Name));
        Assert.Equal(["a:B", "A:c"], config.GetChildren("a").Select(x => x.FullName));
    }

    [Fact]
    public void GetConnectionStrings_ConnectionString_Prior()
    {
        var config = new TestConfig(Create("a:b", "123"), Create("a:b:ConnectionString", "abc"));

        var connectionString = config.GetConnectionStrings("a", "sql").Single();

        Assert.Equal("b", connectionString.Name);
        Assert.Equal("abc", connectionString.ConnectionString);
        Assert.Equal("sql", connectionString.ProviderName);
    }

    [Fact]
    public void GetConnectionStrings_ProviderName()
    {
        var config = new TestConfig(Create("a:b", "123"), Create("a:b:ProviderName", "abc"));

        var connectionString = config.GetConnectionStrings("a", "sql").Single();

        Assert.Equal("123", connectionString.ConnectionString);
        Assert.Equal("abc", connectionString.ProviderName);
    }

    [Fact]
    public void GetConnectionStrings_No_Prefix()
    {
        var config = new TestConfig(Create("a", "123"));

        var connectionString = config.GetConnectionStrings("", "sql").Single();

        Assert.Equal("a", connectionString.Name);
        Assert.Equal("123", connectionString.ConnectionString);
    }

    [Fact]
    public void WithPrefix()
    {
        IConfig config = new TestConfig(Create("a:B", "1"), Create("A:c", "2"), Create("A:C:d", "4"), Create("b", "3"));

        Assert.Same(config, config.WithPrefix("   "));

        config = config.WithPrefix("a");

        Assert.Equal(["B", "c", "C:d"], config.GetPropertyNames());
        Assert.Equal(["1", "2", "4"], config.GetPropertyNames().Select(p => config.TryGetProperty(p, out var v) ? v : ""));
    }

    private static KeyValuePair<string, string> Create(string key, string value) => new(key, value);
}
