using System.Collections.Generic;
using System.Linq;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace EasyNotePowerToyExtension;

internal sealed partial class EasyNoteSettingsPage : ContentPage
{
    internal static readonly Settings Settings = new();

    static EasyNoteSettingsPage()
    {
        Settings.Add(new ChoiceSetSetting("defaultFolder", new List<ChoiceSetSetting.Choice>())
        {
            Label = "默认分组",
            Description = "快速记录便签时保存到的分组",
        });
    }

    public EasyNoteSettingsPage()
    {
        Name = "设置";
        Title = "EasyNote 扩展设置";
        Icon = new IconInfo("\uE713");
        RefreshChoices();
        Settings.SettingsChanged += OnSettingsChanged;
    }

    private void OnSettingsChanged(object? sender, Settings args)
    {
    }

    public override IContent[] GetContent()
    {
        return Settings.ToContent();
    }

    internal static void RefreshChoices()
    {
        var storage = new NoteStorageService();
        var folders = storage.LoadFolders();
        var choices = folders.Select(f => new ChoiceSetSetting.Choice(f.Name, f.Id)).ToList();

        if (Settings.TryGetSetting<ChoiceSetSetting>("defaultFolder", out var cs) && cs is not null)
        {
            cs.Choices = choices;
        }
    }
}
