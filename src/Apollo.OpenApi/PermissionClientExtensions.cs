using Com.Ctrip.Framework.Apollo.OpenApi.Model;

namespace Com.Ctrip.Framework.Apollo.OpenApi;

public static class PermissionClientExtensions
{
    extension(IAppClusterClient client)
    {
        /// <summary>Checks an application permission for a user.</summary>
        public Task<PermissionCondition?> GetAppPermission(string permissionType, string userId, CancellationToken cancellationToken = default) =>
            client.ThrowIfNull().Get<PermissionCondition>($"apps/{Segment(client.AppId)}/permissions/{Segment(permissionType)}?userId={Query(userId)}", cancellationToken);

        /// <summary>Checks a namespace permission for a user.</summary>
        public Task<PermissionCondition?> GetNamespacePermission(string namespaceName, string permissionType, string userId, CancellationToken cancellationToken = default) =>
            client.ThrowIfNull().Get<PermissionCondition>($"apps/{Segment(client.AppId)}/namespaces/{Segment(namespaceName)}/permissions/{Segment(permissionType)}?userId={Query(userId)}", cancellationToken);

        /// <summary>Checks an environment-specific namespace permission for a user.</summary>
        public Task<PermissionCondition?> GetEnvNamespacePermission(string env, string namespaceName, string permissionType, string userId, CancellationToken cancellationToken = default) =>
            client.ThrowIfNull().Get<PermissionCondition>($"apps/{Segment(client.AppId)}/envs/{Segment(env)}/namespaces/{Segment(namespaceName)}/permissions/{Segment(permissionType)}?userId={Query(userId)}", cancellationToken);

        /// <summary>Checks a cluster namespace permission for a user.</summary>
        public Task<PermissionCondition?> GetClusterNamespacePermission(string env, string clusterName, string permissionType, string userId, CancellationToken cancellationToken = default) =>
            client.ThrowIfNull().Get<PermissionCondition>($"apps/{Segment(client.AppId)}/envs/{Segment(env)}/clusters/{Segment(clusterName)}/namespaces/permissions/{Segment(permissionType)}?userId={Query(userId)}", cancellationToken);
    }

    /// <summary>Checks whether a user is a Portal super administrator.</summary>
    public static Task<PermissionCondition?> GetRootPermission(this IOpenApiClient client, string userId, CancellationToken cancellationToken = default) =>
        client.ThrowIfNull().Get<PermissionCondition>($"permissions/root?userId={Query(userId)}", cancellationToken);

    private static string Segment(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        return Uri.EscapeDataString(value);
    }

    private static string Query(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        return WebUtility.UrlEncode(value);
    }
}
