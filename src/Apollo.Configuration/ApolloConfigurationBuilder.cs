using Com.Ctrip.Framework.Apollo.Internals;

namespace Com.Ctrip.Framework.Apollo;

internal sealed class ApolloConfigurationBuilder(IConfigurationBuilder builder, IConfigRepositoryFactory configRepositoryFactory) : IApolloConfigurationBuilder
{
    public IConfigRepositoryFactory ConfigRepositoryFactory { get; } = configRepositoryFactory;

    public IConfigurationBuilder Add(IConfigurationSource source) => builder.Add(source);

    public IConfigurationRoot Build() => builder.Build();

    public IDictionary<string, object> Properties => builder.Properties;

    public IList<IConfigurationSource> Sources => builder.Sources;
}
