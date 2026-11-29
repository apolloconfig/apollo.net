using Com.Ctrip.Framework.Apollo;
using Com.Ctrip.Framework.Apollo.OpenApi;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddApolloOpenApi() =>
            services.AddApolloOpenApi(ServiceLifetime.Singleton);

        public IServiceCollection AddApolloOpenApi(ServiceLifetime lifetime,
            string handlerName = "")
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddHttpClient();

            if (lifetime == ServiceLifetime.Singleton)
                services.TryAddSingleton<IOpenApiFactory>(provider => new OpenApiFactory(
                    provider.GetRequiredService<IOptions<OpenApiOptions>>().Value,
                    () => provider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(handlerName), false));
            else
                services.TryAdd(new ServiceDescriptor(typeof(IOpenApiFactory), provider => new OpenApiFactory(
                        provider.GetRequiredService<IOptionsSnapshot<OpenApiOptions>>().Value,
                        () => provider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(handlerName), false),
                    lifetime));

            return services;
        }
    }
}
