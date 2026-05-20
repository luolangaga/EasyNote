using System.Collections.ObjectModel;

namespace EasyNote.Models;

public sealed class TreeFolderNode
{
    public FolderModel Folder { get; set; } = null!;
    public ObservableCollection<NoteModel> Notes { get; } = [];
    public string Name => Folder.Name;
    public string FolderId => Folder.Id;
}