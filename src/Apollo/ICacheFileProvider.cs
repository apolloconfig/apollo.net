using Com.Ctrip.Framework.Apollo.Core.Utils;

namespace Com.Ctrip.Framework.Apollo;

public interface ICacheFileProvider
{
    Task<Properties?> Get(string configFile);

    Task Save(string configFile, Properties properties);
}

public class LocalPlaintextCacheFileProvider : ICacheFileProvider
{
    public async Task<Properties?> Get(string configFile)
    {
        if (!File.Exists(configFile)) return null;
#if NETFRAMEWORK
        using var reader = new FileStream(configFile, FileMode.Open);
#else
        var reader = new FileStream(configFile, FileMode.Open);
        await using var reader1 = reader.ConfigureAwait(false);
#endif
        return await Properties.Read(reader).ConfigureAwait(false);
    }

    public async Task Save(string configFile, Properties properties)
    {
#if NETFRAMEWORK
        using var file = new FileStream(configFile, FileMode.Create);
#else
        var file = new FileStream(configFile, FileMode.Create);
        await using var file1 = file.ConfigureAwait(false);
#endif
        await properties.ThrowIfNull().Store(file).ConfigureAwait(false);
    }
}
