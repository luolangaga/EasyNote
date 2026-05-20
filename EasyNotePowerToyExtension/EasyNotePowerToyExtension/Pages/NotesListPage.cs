using System;
using System.Linq;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace EasyNotePowerToyExtension;

internal sealed partial class NotesListPage : ListPage
{
    private readonly NoteStorageService _storage;
    private readonly string _folderId;

    public NotesListPage(NoteStorageService storage, string folderId = "")
    {
        _storage = storage;
        _folderId = folderId;
        Icon = new IconInfo("\uE8A5");
        Name = "浏览便签";
        Title = "便签列表";
        ShowDetails = true;
    }

    public override IListItem[] GetItems()
    {
        var notes = _storage.LoadNotesByFolder(_folderId);
        return notes.Select(n => new ListItem(new NoteDetailPage(_storage, n))
        {
            Title = n.Title,
            Subtitle = n.Content.Length > 100 ? n.Content[..100] + "..." : n.Content,
            Details = new Details()
            {
                Title = n.Title,
                Body = n.Content.Length > 500 ? n.Content[..500] + "..." : n.Content,
            },
            Tags = n.Tags.Select(t => new Tag(t)).ToArray(),
            Icon = new IconInfo("\uE8A5"),
        }).ToArray();
    }
}

internal sealed partial class NoteDetailPage : ContentPage
{
    private readonly NoteStorageService _storage;
    private readonly NoteInfo _note;

    public NoteDetailPage(NoteStorageService storage, NoteInfo note)
    {
        _storage = storage;
        _note = note;
        Title = note.Title;
        Name = "查看便签";
        Icon = new IconInfo("\uE8A5");

        Commands = [
            new CommandContextItem(new DeleteNoteCommand(_storage, note.Id))
            {
                Title = "删除便签",
                Icon = new IconInfo("\uE74D"),
            },
        ];
    }

    public override IContent[] GetContent()
    {
        var md = $"# {_note.Title}\n\n{_note.Content}";
        return [new MarkdownContent(md)];
    }
}

internal sealed partial class DeleteNoteCommand : InvokableCommand
{
    private readonly NoteStorageService _storage;
    private readonly Guid _noteId;

    public DeleteNoteCommand(NoteStorageService storage, Guid noteId)
    {
        _storage = storage;
        _noteId = noteId;
        Name = "删除便签";
        Icon = new IconInfo("\uE74D");
    }

    public override CommandResult Invoke()
    {
        var confirmArgs = new ConfirmationArgs
        {
            Title = "确认删除",
            Description = "确定要删除这条便签吗？此操作无法撤销。",
            PrimaryCommand = new AnonymousCommand(() =>
            {
                _storage.DeleteNote(_noteId);
                var toast = new ToastStatusMessage("便签已删除");
                toast.Show();
            })
            {
                Name = "删除",
                Result = CommandResult.GoBack(),
            },
        };
        return CommandResult.Confirm(confirmArgs);
    }
}
