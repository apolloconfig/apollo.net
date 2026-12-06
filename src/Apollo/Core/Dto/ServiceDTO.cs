namespace Com.Ctrip.Framework.Apollo.Core.Dto;

internal sealed class ServiceDto
{
    public string? AppName { get; set; }

    public string HomepageUrl { get; set; } = "http://localhost:8080";

    public string? InstanceId { get; set; }
}
