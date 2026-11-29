namespace Com.Ctrip.Framework.Apollo.ConfigAdapter;

internal static class ConfigurationPath
{
    internal static string Combine(params string[] pathSegments) =>
        string.Join(":", pathSegments.ThrowIfNull());

    internal static string Combine(IEnumerable<string> pathSegments) =>
        string.Join(":", pathSegments.ThrowIfNull());
}
