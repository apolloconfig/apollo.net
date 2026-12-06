using Com.Ctrip.Framework.Apollo.OpenApi.Model;

namespace Com.Ctrip.Framework.Apollo.OpenApi;

public static class UserTokenClientExtensions
{
    /// <summary>Returns the current Apollo 3.0 user token identity, scopes and available actions.</summary>
    public static Task<UserTokenCapability?> GetUserTokenCapabilities(this IOpenApiClient client, CancellationToken cancellationToken = default) =>
        client.ThrowIfNull().Get<UserTokenCapability>("user-tokens/current/capabilities", cancellationToken);
}
