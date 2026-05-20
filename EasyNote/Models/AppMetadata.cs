namespace EasyNote.Models;

public sealed class AppMetadata
{
    public List<FolderModel> Folders { get; set; } = [];
    public List<NoteMetadata> Notes { get; set; } = [];
    public List<NoteMetadata> Trash { get; set; } = [];
}

public sealed class NoteMetadata
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string FolderId { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];
    public bool IsPinned { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}