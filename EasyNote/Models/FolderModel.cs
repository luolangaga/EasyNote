namespace EasyNote.Models;

public sealed class FolderModel
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public int Order { get; set; }
    public bool IsDefault { get; set; }
}