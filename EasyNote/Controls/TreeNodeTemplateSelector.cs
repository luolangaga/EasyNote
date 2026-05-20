using EasyNote.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyNote.Controls;

public sealed class TreeNodeTemplateSelector : DataTemplateSelector
{
    public DataTemplate FolderTemplate { get; set; } = null!;
    public DataTemplate NoteTemplate { get; set; } = null!;
    public DataTemplate PinnedNoteTemplate { get; set; } = null!;

    protected override DataTemplate SelectTemplateCore(object item)
    {
        if (item is TreeViewNode node)
        {
            if (node.Content is FolderModel) return FolderTemplate;
            if (node.Content is NoteModel note && note.IsPinned) return PinnedNoteTemplate;
            if (node.Content is NoteModel) return NoteTemplate;
        }
        return NoteTemplate;
    }
}