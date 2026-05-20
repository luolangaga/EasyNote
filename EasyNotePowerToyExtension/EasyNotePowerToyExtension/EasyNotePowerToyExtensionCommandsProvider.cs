using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace EasyNotePowerToyExtension;

public partial class EasyNotePowerToyExtensionCommandsProvider : CommandProvider
{
    private readonly NoteStorageService _storage;
    private readonly ICommandItem[] _commands;
    private readonly ICommandItem _dockBand;

    public EasyNotePowerToyExtensionCommandsProvider()
    {
        _storage = new NoteStorageService();
        DisplayName = "EasyNote";
        Id = "com.easynote.cmdpal";
        Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png");

        var mainPage = new EasyNotePowerToyExtensionPage(_storage);
        var quickNotePage = new QuickNoteFormPage(_storage);

        _commands = [
            new CommandItem(mainPage) { Title = "EasyNote", Subtitle = "便签管理" },
            new CommandItem(quickNotePage) { Title = "快速记录便签", Subtitle = "快速创建一条新便签" },
        ];

        var quickNoteItem = new ListItem(new QuickNoteFormPage(_storage))
        {
            Title = "快速记录",
            Icon = new IconInfo("\uE70B"),
        };
        var browseNotesItem = new ListItem(new NotesListPage(_storage))
        {
            Title = "浏览便签",
            Icon = new IconInfo("\uE8A5"),
        };

        _dockBand = new WrappedDockItem(
            [quickNoteItem, browseNotesItem],
            "com.easynote.cmdpal.dock",
            "EasyNote");
    }

    public override ICommandItem[] TopLevelCommands() => _commands;

    public override ICommandItem[]? GetDockBands() => [_dockBand];
}
