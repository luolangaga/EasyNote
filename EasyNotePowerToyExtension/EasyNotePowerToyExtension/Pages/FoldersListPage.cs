using System.Linq;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace EasyNotePowerToyExtension;

internal sealed partial class FoldersListPage : ListPage
{
    private readonly NoteStorageService _storage;

    public FoldersListPage(NoteStorageService storage)
    {
        _storage = storage;
        Icon = new IconInfo("\uE8B7");
        Name = "浏览分组";
        Title = "便签分组";
    }

    public override IListItem[] GetItems()
    {
        var folders = _storage.LoadFolders();
        return folders.Select(f => new ListItem(new NotesListPage(_storage, f.Id))
        {
            Title = f.Name,
            Subtitle = f.IsDefault ? "默认分组" : "",
            Icon = new IconInfo("\uE8B7"),
        }).ToArray();
    }
}