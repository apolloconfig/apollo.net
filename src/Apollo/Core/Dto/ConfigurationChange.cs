namespace Com.Ctrip.Framework.Apollo.Core.Dto;

internal sealed class ConfigurationChange
{
    public string? Key { get; set; }

    public string? NewValue { get; set; }

    public string? ConfigurationChangeType { get; set; }
}
