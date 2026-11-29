using Com.Ctrip.Framework.Apollo;
using Com.Ctrip.Framework.Apollo.Internals;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.Configuration;

public static class ApolloConfigurationExtensions
{
    extension(IConfigurationBuilder builder)
    {
        public IApolloConfigurationBuilder AddApollo(IConfiguration apolloConfiguration) =>
            builder.AddApollo(apolloConfiguration.Get<ApolloOptions>() ?? new());

        public IApolloConfigurationBuilder AddApollo(string appId, string metaServer) =>
            builder.AddApollo(new ApolloOptions { AppId = appId, MetaServer = metaServer });

        public IApolloConfigurationBuilder AddApollo(IApolloOptions options)
        {
            if (builder.ThrowIfNull().Properties.ContainsKey(typeof(ApolloConfigurationExtensions).FullName!))
                throw new InvalidOperationException("Do not repeat init apollo.");

            var repositoryFactory = new ConfigRepositoryFactory(options.ThrowIfNull());

            var acb = new ApolloConfigurationBuilder(builder, repositoryFactory);
            if (options is ApolloOptions { Namespaces: not null } ao)
                foreach (var ns in ao.Namespaces) acb.AddNamespace(ns);

            builder.Properties[typeof(ApolloConfigurationExtensions).FullName!] = acb;

            return acb;
        }

        public IApolloConfigurationBuilder AddApollo() =>
            !builder.ThrowIfNull().Properties.TryGetValue(typeof(ApolloConfigurationExtensions).FullName!, out var apolloBuilder)
                ? throw new InvalidOperationException("Please call 'AddApollo(options)' to init apollo at the beginning.")
                : (IApolloConfigurationBuilder)(ApolloConfigurationBuilder)apolloBuilder;
    }

    extension(IConfigurationManager manager)
    {
        /// <param name="key">apollo config prefix</param>
        public IApolloConfigurationBuilder AddApollo(string key = "apollo") =>
            manager.AddApollo(manager.Build().GetSection(key));
    }
}
