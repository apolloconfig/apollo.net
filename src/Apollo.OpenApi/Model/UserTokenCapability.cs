namespace Com.Ctrip.Framework.Apollo.OpenApi.Model;

public class UserTokenCapability
{
    public string? AuthType { get; set; }

    public string? UserId { get; set; }

    public long TokenId { get; set; }

    public string? TokenName { get; set; }

    public string? TokenPrefix { get; set; }

    public int RateLimit { get; set; }

    public DateTime? Expires { get; set; }

    public DateTime? DataChangeCreatedTime { get; set; }

    public bool DenyAll { get; set; }

    public bool AllOperations { get; set; }

    public IReadOnlyCollection<string>? Operations { get; set; }

    public bool AllApps { get; set; }

    public IReadOnlyCollection<string>? AppIds { get; set; }

    public bool AllEnvs { get; set; }

    public IReadOnlyCollection<string>? Envs { get; set; }

    public bool AllNamespaces { get; set; }

    public IReadOnlyCollection<UserTokenNamespaceScope>? Namespaces { get; set; }

    public IReadOnlyCollection<UserTokenAction>? Actions { get; set; }
}

public class UserTokenNamespaceScope
{
    public string? AppId { get; set; }

    public string? Env { get; set; }

    public string? ClusterName { get; set; }

    public string? NamespaceName { get; set; }
}

public class UserTokenAction
{
    public string? Id { get; set; }

    public string? Method { get; set; }

    public string? Path { get; set; }

    public IReadOnlyCollection<string>? RequiredOperations { get; set; }

    public IReadOnlyCollection<string>? GrantedOperations { get; set; }

    public string? OperationMatch { get; set; }

    public string? ResourceScope { get; set; }

    public string? Description { get; set; }
}
