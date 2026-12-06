using Com.Ctrip.Framework.Apollo.OpenApi.Model;

namespace Com.Ctrip.Framework.Apollo.OpenApi;

public static class OrganizationClientExtensions
{
    /// <summary>Returns the organizations configured in Apollo Portal.</summary>
    public static Task<IReadOnlyList<Organization>?> GetOrganizations(this IOpenApiClient client, CancellationToken cancellationToken = default) =>
        client.ThrowIfNull().Get<IReadOnlyList<Organization>>("organizations", cancellationToken);
}
