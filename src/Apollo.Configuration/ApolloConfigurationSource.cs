using Com.Ctrip.Framework.Apollo.Internals;

namespace Com.Ctrip.Framework.Apollo;

[DebuggerDisplay("apollo {" + nameof(ConfigRepository) + "}[{" + nameof(SectionKey) + "}]")]
internal class ApolloConfigurationSource(string? sectionKey, IConfigRepository configRepository) : IConfigurationSource
{
    public string? SectionKey { get; } = sectionKey;

    public IConfigRepository ConfigRepository { get; } = configRepository;

    private Task? _initializeTask = configRepository.Initialize();

    public IConfigurationProvider Build(IConfigurationBuilder builder)
    {
        Interlocked.Exchange(ref _initializeTask, null)?.ConfigureAwait(false).GetAwaiter().GetResult();

        return new ApolloConfigurationProvider(SectionKey, ConfigRepository);
    }

    public override string ToString() => string.IsNullOrEmpty(SectionKey)
        ? $"apollo {ConfigRepository}"
        : $"apollo {ConfigRepository}[{SectionKey}]";
}
