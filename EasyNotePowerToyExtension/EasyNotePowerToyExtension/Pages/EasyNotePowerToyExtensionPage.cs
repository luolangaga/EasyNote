using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace EasyNotePowerToyExtension;

internal sealed partial class EasyNotePowerToyExtensionPage : ListPage
{
    private readonly NoteStorageService _storage;

    public EasyNotePowerToyExtensionPage(NoteStorageService storage)
    {
        _storage = storage;
        Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png");
        Title = "EasyNote";
        Name = "Open";
    }

    public override IListItem[] GetItems()
    {
        return [
            new ListItem(new QuickNoteFormPage(_storage))
            {
                Title = "快速记录便签",
                Subtitle = "快速创建一条新便签",
                Icon = new IconInfo("\uE70B"),
            },
            new ListItem(new NotesListPage(_storage))
            {
                Title = "浏览所有便签",
                Subtitle = "查看和搜索已有便签",
                Icon = new IconInfo("\uE8A5"),
            },
            new ListItem(new FoldersListPage(_storage))
            {
                Title = "按分组浏览",
                Subtitle = "按分组查看便签",
                Icon = new IconInfo("\uE8B7"),
            },
            new ListItem(new EasyNoteSettingsPage())
            {
                Title = "设置",
                Subtitle = "配置 EasyNote 扩展",
                Icon = new IconInfo("\uE713"),
            },
        ];
    }
}
