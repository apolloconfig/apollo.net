namespace Com.Ctrip.Framework.Apollo.OpenApi;

public class OpenApiOptions
{
    public Uri? PortalUrl { get; set; }

    /// <summary>Consumer token, or an Apollo 3.0 user access token beginning with apollo_pat_.</summary>
    public string? Token { get; set; }

    /// <summary>超时(ms)</summary>
    public int Timeout { get; set; } = 5000;
}
