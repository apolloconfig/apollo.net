namespace Com.Ctrip.Framework.Apollo.OpenApi.Model;

public class AppRoleUsers
{
    public string? AppId { get; set; }

    public IReadOnlyList<UserInfo>? MasterUsers { get; set; }
}

public class NamespaceRoleUsers
{
    public string? AppId { get; set; }

    public string? NamespaceName { get; set; }

    public string? Env { get; set; }

    public string? Cluster { get; set; }

    public IReadOnlyList<UserInfo>? ModifyRoleUsers { get; set; }

    public IReadOnlyList<UserInfo>? ReleaseRoleUsers { get; set; }
}
