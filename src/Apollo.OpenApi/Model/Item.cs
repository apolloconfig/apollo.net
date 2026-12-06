namespace Com.Ctrip.Framework.Apollo.OpenApi.Model;

public class Item : BaseModel
{
    public string? Key { get; set; }

    public string? Value { get; set; }

    /// <summary>Apollo item type: 0 string, 1 number, 2 boolean, 3 JSON. Null leaves the existing type unchanged on update.</summary>
    public int? Type { get; set; }

    public string? Comment { get; set; }
}
