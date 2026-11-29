namespace Com.Ctrip.Framework.Apollo.OpenApi.Model;

public class User
{
    public string? Username { get; set; }

    public string? UserDisplayName { get; set; }

    public string? Password { get; set; }

    public string? Email { get; set; }

    public int Enabled { get; set; }
}

public class UserInfo
{
    public string? UserId { get; set; }

    public string? Name { get; set; }

    public string? Email { get; set; }

    public int Enabled { get; set; }
}
