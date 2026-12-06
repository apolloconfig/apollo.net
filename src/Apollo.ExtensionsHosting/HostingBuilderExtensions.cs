using Com.Ctrip.Framework.Apollo;
using Microsoft.Extensions.Configuration;

#if Web
using IHostBuilder = Microsoft.AspNetCore.Hosting.IWebHostBuilder;

namespace Microsoft.AspNetCore.Hosting;

#pragma warning disable SA1649
public static class WebHostingBuilderExtensions
#else
namespace Microsoft.Extensions.Hosting;

public static class HostingBuilderExtensions
#endif
{
    extension(IHostBuilder hostBuilder)
    {
        /// <param name="fromAppConfiguration">apollo config source. false: environment variables, commandline and so on, true：appsettings.json and so on</param>
        /// <param name="key">apollo config prefix</param>
        public IHostBuilder AddApollo(bool fromAppConfiguration = true, string key = "apollo") =>
            fromAppConfiguration
                ? hostBuilder.ConfigureAppConfiguration((_, builder) =>
                    builder.AddApollo(builder.Build().GetSection(key)))
                : hostBuilder.ConfigureAppConfiguration((context, builder) =>
                    builder.AddApollo(context.Configuration.GetSection(key)));

        public IHostBuilder AddApollo(string appId, string metaServer) =>
            hostBuilder.ConfigureAppConfiguration((_, builder) => builder.AddApollo(appId, metaServer));

        public IHostBuilder AddApollo(Action<ApolloOptions> configure)
        {
            var options = new ApolloOptions();

            ArgumentNullException.ThrowIfNull(configure);

            configure(options);

            return hostBuilder.ConfigureAppConfiguration((_, builder) => builder.AddApollo(options));
        }
    }
}
