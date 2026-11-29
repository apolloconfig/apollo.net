using Com.Ctrip.Framework.Apollo.Core;
using Com.Ctrip.Framework.Apollo.Enums;

namespace Com.Ctrip.Framework.Apollo;

public static class ApolloConfigurationBuilderExtensions
{
    extension(IApolloConfigurationBuilder builder)
    {
        /// <summary>
        /// Add default namespace(application)，equivalent to AddNamespace(ConfigConsts.NamespaceApplication)
        /// </summary>
        /// <param name="format">The content format of the default namespace</param>
        public IApolloConfigurationBuilder AddDefault(ConfigFileFormat format = ConfigFileFormat.Properties) =>
            builder.AddNamespace(ConfigConsts.NamespaceApplication, null, format);

        /// <summary>
        /// Add namespace
        /// </summary>
        /// <param name="namespace">The namespace name</param>
        /// <param name="format">The content format of the <paramref name="namespace"/></param>
        public IApolloConfigurationBuilder AddNamespace(string @namespace, ConfigFileFormat format = ConfigFileFormat.Properties) =>
            builder.AddNamespace(@namespace, null, format);

        /// <summary>
        /// Add namespace
        /// </summary>
        /// <param name="namespace">The namespace name</param>
        /// <param name="sectionKey">As prefix adds to <see cref="IConfiguration"/>, Using <paramref name="sectionKey"/> as an argument to <see cref="IConfiguration.GetSection(string)"/> to get the content of <paramref name="namespace"/>.</param>
        /// <param name="format">The content format of the <paramref name="namespace"/></param>
        public IApolloConfigurationBuilder AddNamespace(string @namespace, string? sectionKey, ConfigFileFormat format = ConfigFileFormat.Properties)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(@namespace);

            if (format is < ConfigFileFormat.Properties or > ConfigFileFormat.Txt)
                throw new ArgumentOutOfRangeException(nameof(format), format, $"minimum:{ConfigFileFormat.Properties}，maximum:{ConfigFileFormat.Txt}");

            if (format != ConfigFileFormat.Properties) @namespace += "." + format.GetString();

            var configRepository = builder.ThrowIfNull().ConfigRepositoryFactory.GetConfigRepository(@namespace);

            var previous = builder.Sources.FirstOrDefault(source =>
                source is ApolloConfigurationSource apollo &&
                apollo.SectionKey == sectionKey &&
                apollo.ConfigRepository == configRepository);

            if (previous != null)
            {
                builder.Sources.Remove(previous);
                builder.Sources.Add(previous);
            }
            else builder.Add(new ApolloConfigurationSource(sectionKey, configRepository));

            return builder;
        }
    }
}
