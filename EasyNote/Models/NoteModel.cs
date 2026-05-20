using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace EasyNote.Models;

public sealed class NoteModel : INotifyPropertyChanged
{
    public Guid Id { get; set; } = Guid.NewGuid();

    private string _title = string.Empty;
    public string Title
    {
        get => _title;
        set { if (_title != value) { _title = value; OnPropertyChanged(); } }
    }

    private string _content = string.Empty;
    public string Content
    {
        get => _content;
        set { if (_content != value) { _content = value; OnPropertyChanged(); } }
    }

    private string _folderId = string.Empty;
    public string FolderId
    {
        get => _folderId;
        set { if (_folderId != value) { _folderId = value; OnPropertyChanged(); } }
    }

    private List<string> _tags = [];
    public List<string> Tags
    {
        get => _tags;
        set { _tags = value; OnPropertyChanged(); }
    }

    private bool _isPinned;
    public bool IsPinned
    {
        get => _isPinned;
        set { if (_isPinned != value) { _isPinned = value; OnPropertyChanged(); } }
    }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public string FileName => $"{Id:N}.md";

    public string TagsDisplay => Tags.Count > 0 ? string.Join(", ", Tags) : string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}