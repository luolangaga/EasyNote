using System.Text.Json.Nodes;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace EasyNotePowerToyExtension;

internal sealed partial class QuickNoteFormPage : ContentPage
{
    private readonly NoteStorageService _storage;
    private readonly QuickNoteForm _form;

    public QuickNoteFormPage(NoteStorageService storage)
    {
        _storage = storage;
        _form = new QuickNoteForm(storage);
        Name = "新建便签";
        Title = "快速记录便签";
        Icon = new IconInfo("\uE70B");
    }

    public override IContent[] GetContent() => [_form];
}

internal sealed partial class QuickNoteForm : FormContent
{
    private readonly NoteStorageService _storage;

    public QuickNoteForm(NoteStorageService storage)
    {
        _storage = storage;
        TemplateJson = """
{
    "$schema": "http://adaptivecards.io/schemas/adaptive-card.json",
    "type": "AdaptiveCard",
    "version": "1.6",
    "body": [
        {
            "type": "TextBlock",
            "size": "medium",
            "weight": "bolder",
            "text": "快速记录便签",
            "horizontalAlignment": "center",
            "wrap": true,
            "style": "heading"
        },
        {
            "type": "Input.Text",
            "label": "标题",
            "style": "text",
            "id": "NoteTitle",
            "placeholder": "输入便签标题（可选）"
        },
        {
            "type": "Input.Text",
            "label": "内容",
            "style": "text",
            "isMultiline": true,
            "id": "NoteContent",
            "isRequired": true,
            "errorMessage": "请输入便签内容",
            "placeholder": "输入便签内容..."
        }
    ],
    "actions": [
        {
            "type": "Action.Submit",
            "title": "保存",
            "data": {
                "action": "save"
            }
        }
    ]
}
""";
    }

    public override CommandResult SubmitForm(string payload)
    {
        var formInput = JsonNode.Parse(payload)?.AsObject();
        if (formInput == null)
            return CommandResult.GoHome();

        var title = formInput["NoteTitle"]?.ToString() ?? string.Empty;
        var content = formInput["NoteContent"]?.ToString() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(content))
            return CommandResult.GoHome();

        var defaultFolder = string.Empty;
        if (EasyNoteSettingsPage.Settings.TryGetSetting<ChoiceSetSetting>("defaultFolder", out var cs) && cs is not null)
        {
            defaultFolder = cs.Value ?? string.Empty;
        }

        var note = _storage.CreateNote(title, content, defaultFolder);

        var toast = new ToastStatusMessage($"便签已保存：{note.Title}");
        toast.Show();

        return CommandResult.Dismiss();
    }
}
