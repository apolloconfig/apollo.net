using Com.Ctrip.Framework.Apollo.OpenApi.Model;

namespace Com.Ctrip.Framework.Apollo.OpenApi;

public static class PermissionClientExtensions
{
    extension(IAppClusterClient client)
    {
        /// <summary>Lists application master users.</summary>
        public Task<AppRoleUsers?> GetAppRoleUsers(CancellationToken cancellationToken = default) =>
            client.ThrowIfNull().Get<AppRoleUsers>($"apps/{Segment(client.AppId)}/role-users", cancellationToken);

        /// <summary>Lists namespace role users.</summary>
        public Task<NamespaceRoleUsers?> GetNamespaceRoleUsers(string namespaceName, CancellationToken cancellationToken = default) =>
            client.ThrowIfNull().Get<NamespaceRoleUsers>($"apps/{Segment(client.AppId)}/namespaces/{Segment(namespaceName)}/role-users", cancellationToken);

        /// <summary>Lists environment-specific namespace role users.</summary>
        public Task<NamespaceRoleUsers?> GetEnvNamespaceRoleUsers(string env, string namespaceName, CancellationToken cancellationToken = default) =>
            client.ThrowIfNull().Get<NamespaceRoleUsers>($"apps/{Segment(client.AppId)}/envs/{Segment(env)}/namespaces/{Segment(namespaceName)}/role-users", cancellationToken);

        /// <summary>Lists cluster namespace role users.</summary>
        public Task<NamespaceRoleUsers?> GetClusterNamespaceRoleUsers(string env, string clusterName, CancellationToken cancellationToken = default) =>
            client.ThrowIfNull().Get<NamespaceRoleUsers>($"apps/{Segment(client.AppId)}/envs/{Segment(env)}/clusters/{Segment(clusterName)}/namespaces/role-users", cancellationToken);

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
