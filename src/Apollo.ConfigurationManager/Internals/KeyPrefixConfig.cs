namespace Com.Ctrip.Framework.Apollo.Internals;

internal sealed class KeyPrefixConfig(IConfig config, string keyPrefix) : ConfigWrapper(config)
{
    private readonly string _keyPrefix = keyPrefix + ":";

    public override bool TryGetProperty(string key, [NotNullWhen(true)] out string? value) =>
        Config.TryGetProperty(_keyPrefix + key, out value);

    public override IEnumerable<string> GetPropertyNames() => Config.GetPropertyNames()
        .Where(propertyName => propertyName.Length > _keyPrefix.Length &&
            propertyName.StartsWith(_keyPrefix, StringComparison.OrdinalIgnoreCase))
        .Select(propertyName => propertyName[_keyPrefix.Length..]);
}
