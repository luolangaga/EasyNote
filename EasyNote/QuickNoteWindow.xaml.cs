using EasyNote.Models;
using EasyNote.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Windowing;

namespace EasyNote;

public sealed partial class QuickNoteWindow : Window
{
    private bool _isPinned;
    private bool _isClosing;

    public QuickNoteWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(QuickNoteTitleBar);

        AppWindow.Title = "快捷便签";

        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        var settings = settingsService.Settings;
        AppWindow.Resize(new Windows.Graphics.SizeInt32(settings.QuickNoteWidth, settings.QuickNoteHeight));

        AppWindow.SetIcon("Assets/AppIcon.ico");

        ApplyBackground(settings.QuickNoteBackground);

        CenterOnScreen();
        Closed += OnQuickNoteClosed;

        TitleBox.Focus(FocusState.Programmatic);
    }

    private void ApplyBackground(string bgPath)
    {
        if (string.IsNullOrEmpty(bgPath) || !File.Exists(bgPath)) return;
        try
        {
            QuickNoteBackgroundBrush.ImageSource = new BitmapImage(new Uri(bgPath));
        }
        catch { }
    }

    private void CenterOnScreen()
    {
        var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Nearest)?.WorkArea;
        if (area is null) return;
        AppWindow.Move(new Windows.Graphics.PointInt32(
            (area.Value.Width - AppWindow.Size.Width) / 2,
            (area.Value.Height - AppWindow.Size.Height) / 2));
    }

    private void OnPinClick(object sender, RoutedEventArgs e)
    {
        _isPinned = !_isPinned;
        PinIcon.Glyph = _isPinned ? "\uE719" : "\uE718";
        PinButton.IsChecked = _isPinned;

        var presenter = OverlappedPresenter.Create();
        presenter.IsAlwaysOnTop = _isPinned;
        presenter.IsResizable = true;
        presenter.SetBorderAndTitleBar(true, true);
        AppWindow.SetPresenter(presenter);
    }

    private void OnQuickNoteClosed(object sender, WindowEventArgs args)
    {
        if (_isClosing) return;

        var title = TitleBox.Text.Trim();
        var content = ContentBox.Text.Trim();

        if (string.IsNullOrEmpty(title) && string.IsNullOrEmpty(content))
            return;

        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        var settings = settingsService.Settings;

        switch (settings.QuickNoteSaveMode)
        {
            case QuickNoteSaveMode.Discard:
                return;
            case QuickNoteSaveMode.SaveToDefault:
                _ = SaveToFolderAsync(settings.QuickNoteDefaultFolderId);
                return;
            case QuickNoteSaveMode.Ask:
            default:
                args.Handled = true;
                _isClosing = true;
                _ = ShowSaveDialogAsync();
                break;
        }
    }

    private async Task ShowSaveDialogAsync()
    {
        var noteService = App.Services.GetRequiredService<INoteService>();
        var folders = await noteService.LoadFoldersAsync();

        var panel = new StackPanel { Spacing = 12 };

        var folderCombo = new ComboBox
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            PlaceholderText = "选择分组"
        };
        foreach (var f in folders)
            folderCombo.Items.Add(f.Name);
        if (folders.Count > 0)
            folderCombo.SelectedIndex = 0;
        panel.Children.Add(new TextBlock { Text = "保存快捷便签到哪个分组？" });
        panel.Children.Add(folderCombo);

        var dialog = new ContentDialog
        {
            Title = "保存便签",
            Content = panel,
            PrimaryButtonText = "保存",
            SecondaryButtonText = "不保存",
            CloseButtonText = "取消",
            DefaultButton = (ContentDialogButton)ContentDialogResult.Primary,
            XamlRoot = Content.XamlRoot
        };

        var result = await dialog.ShowAsync();

        if (result == ContentDialogResult.Primary && folderCombo.SelectedIndex >= 0)
        {
            var folder = folders[folderCombo.SelectedIndex];
            await SaveToFolderAsync(folder.Id);
        }

        Close();
    }

    private async Task SaveToFolderAsync(string folderId)
    {
        var noteService = App.Services.GetRequiredService<INoteService>();
        var title = string.IsNullOrWhiteSpace(TitleBox.Text) ? "快捷便签" : TitleBox.Text.Trim();
        var note = await noteService.CreateAsync(folderId);
        note.Title = title;
        note.Content = ContentBox.Text;
        await noteService.SaveAsync(note);
    }
}
