using EasyNote.Controls;
using EasyNote.Dialogs;
using EasyNote.Models;
using EasyNote.Services;
using EasyNote.Services.UI;
using EasyNote.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Input;
using Windows.ApplicationModel.DataTransfer;
using System.ComponentModel;
using System.Globalization;
using Windows.Storage.Pickers;

namespace EasyNote;

public sealed partial class MainWindow : Window
{
    public MainViewModel ViewModel { get; }
    private readonly IImagePickerService _imagePicker;
    private bool _syncScroll;

    public MainWindow()
    {
        ViewModel = App.Services.GetRequiredService<MainViewModel>();
        _imagePicker = App.Services.GetRequiredService<IImagePickerService>();

        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        AppWindow.SetIcon("Assets/AppIcon.ico");
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1280, 800));

        NoteList.DeleteNoteRequested += OnDeleteNoteRequested;
        NoteList.RenameNoteRequested += OnRenameNoteRequested;
        NoteList.PinNoteRequested += OnPinNoteRequested;
        NoteList.MoveNoteRequested += OnMoveNoteRequested;
        NoteList.AddFolderRequested += OnAddFolderRequested;
        NoteList.TagSelected += OnTagSelected;
        NoteList.SettingsRequested += OnSettingsRequested;
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        ViewModel.InsertMarkdownRequested += OnInsertMarkdownRequested;
        RootGrid.Loaded += OnRootGridLoaded;

        BtnTogglePreview.IsChecked = ViewModel.IsPreviewVisible;
        BtnToggleEditor.IsChecked = ViewModel.IsEditorVisible;

        EditorTextBox.Loaded += OnEditorTextBoxLoaded;
        Content.KeyDown += OnWindowKeyDown;

        ApplyMainWindowBackground();
        UpdateStatusBar();
    }

    internal void ApplyMainWindowBackground()
    {
        var settings = App.Services.GetRequiredService<ISettingsService>().Settings;
        if (string.IsNullOrEmpty(settings.MainWindowBackground) || !File.Exists(settings.MainWindowBackground))
        {
            ContentGridBackground.ImageSource = null;
            return;
        }
        try
        {
            ContentGridBackground.ImageSource = new BitmapImage(new Uri(settings.MainWindowBackground));
        }
        catch { }
    }

    private async void OnRootGridLoaded(object sender, RoutedEventArgs e)
    {
        await PreviewWebView.EnsureCoreWebView2Async();
        if (PreviewWebView.CoreWebView2 is not null)
        {
            PreviewWebView.CoreWebView2.WebMessageReceived += OnWebViewMessageReceived;
            PreviewWebView.CoreWebView2.Settings.IsScriptEnabled = true;
            PreviewWebView.CoreWebView2.Settings.AreDefaultScriptDialogsEnabled = false;
            PreviewWebView.CoreWebView2.Settings.IsWebMessageEnabled = true;

            try
            {
                var libsPath = Styles.MarkdownHtmlStyle.GetLibsPath();
                if (Directory.Exists(libsPath))
                {
                    PreviewWebView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                        "easynote.local", libsPath, Microsoft.Web.WebView2.Core.CoreWebView2HostResourceAccessKind.Allow);
                }
            }
            catch { }
        }
        await ViewModel.LoadNotesCommand.ExecuteAsync(null);
    }

    private void OnEditorTextBoxLoaded(object sender, RoutedEventArgs e)
    {
        if (_syncScroll) HookEditorScrollViewer();
    }

    private async void OnDeleteNoteRequested(object? sender, NoteModel note)
    {
        if (await NoteDialogs.ConfirmDeleteAsync(Content.XamlRoot, note.Title))
            await ViewModel.DeleteNoteCommand.ExecuteAsync(note);
    }

    private async void OnRenameNoteRequested(object? sender, NoteModel note)
    {
        var newName = await NoteDialogs.InputRenameAsync(Content.XamlRoot, note.Title);
        if (newName is not null)
        {
            note.Title = newName;
            await ViewModel.RenameNoteCommand.ExecuteAsync(note);
        }
    }

    private async void OnPinNoteRequested(object? sender, NoteModel note)
    {
        await ViewModel.TogglePinCommand.ExecuteAsync(note);
    }

    private async void OnAddFolderRequested(object? sender, string name)
    {
        if (name.StartsWith("__RENAME__|"))
        {
            var parts = name.Split('|');
            if (parts.Length >= 3)
                await ViewModel.RenameFolderCommand.ExecuteAsync(name);
        }
        else if (name.StartsWith("__DELETE__|"))
        {
            var folderId = name.Split('|')[1];
            if (await NoteDialogs.ConfirmDeleteFolderAsync(Content.XamlRoot))
                await ViewModel.DeleteFolderCommand.ExecuteAsync(folderId);
        }
        else
        {
            await ViewModel.CreateFolderCommand.ExecuteAsync(name);
        }
    }

    private async void OnMoveNoteRequested(object? sender, MoveNoteEventArgs e)
    {
        await ViewModel.MoveNoteAsync(e.Note, e.TargetFolderId);
    }

    private void OnTagSelected(object? sender, string tag)
    {
        ViewModel.SearchQuery = string.IsNullOrEmpty(tag) ? string.Empty : tag;
        ViewModel.DoSearchCommand.Execute(ViewModel.SearchQuery);
    }

    private void OnSettingsRequested(object? sender, EventArgs e)
    {
        ContentGrid.Visibility = Visibility.Collapsed;
        SettingsOverlay.Visibility = Visibility.Visible;
        SettingsFrame.Navigate(typeof(Pages.SettingsPage));
    }

    internal void NavigateBackFromSettings()
    {
        SettingsOverlay.Visibility = Visibility.Collapsed;
        ContentGrid.Visibility = Visibility.Visible;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.PreviewHtml))
            UpdatePreview(ViewModel.PreviewHtml);
        else if (e.PropertyName == nameof(MainViewModel.IsEditorVisible) || e.PropertyName == nameof(MainViewModel.IsPreviewVisible))
            UpdatePanelVisibility();
        else if (e.PropertyName == nameof(MainViewModel.WordCount) || e.PropertyName == nameof(MainViewModel.CharCount) || e.PropertyName == nameof(MainViewModel.SortMode))
            UpdateStatusBar();
    }

    private void UpdateStatusBar()
    {
        WordCountText.Text = $"字数: {ViewModel.WordCount}";
        CharCountText.Text = $"字符: {ViewModel.CharCount}";
        SortText.Text = ViewModel.SortMode switch
        {
            NoteSortMode.CreatedTime => "排序: 创建时间",
            NoteSortMode.Title => "排序: 标题",
            _ => "排序: 更新时间"
        };
    }

    internal void UpdatePreview(string html)
    {
        try
        {
            if (PreviewWebView.CoreWebView2 is not null)
            {
                var settings = App.Services.GetRequiredService<ISettingsService>().Settings;
                var bg = string.IsNullOrEmpty(settings.MainWindowBackground) ? null : settings.MainWindowBackground;
                var fullHtml = Styles.MarkdownHtmlStyle.WrapHtml(html, settings.MdStyle, bg);
                PreviewWebView.CoreWebView2.NavigateToString(fullHtml);
                if (_syncScroll)
                {
                    _lastSyncRatio = -1;
                    PreviewWebView.CoreWebView2.NavigationCompleted += OnPreviewNavigationCompleted;
                }
            }
        }
        catch { }
    }

    private void OnPreviewNavigationCompleted(Microsoft.Web.WebView2.Core.CoreWebView2 sender, Microsoft.Web.WebView2.Core.CoreWebView2NavigationCompletedEventArgs args)
    {
        sender.NavigationCompleted -= OnPreviewNavigationCompleted;
        if (!_syncScroll || !args.IsSuccess) return;
        InjectRatioScrollListener();
    }

    private void UpdatePanelVisibility()
    {
        var showEditor = ViewModel.IsEditorVisible;
        var showPreview = ViewModel.IsPreviewVisible;

        EditorBorder.Visibility = showEditor ? Visibility.Visible : Visibility.Collapsed;
        PreviewBorder.Visibility = showPreview ? Visibility.Visible : Visibility.Collapsed;
        Splitter2.Visibility = (showEditor && showPreview) ? Visibility.Visible : Visibility.Collapsed;

        EditorCol.MinWidth = showEditor ? 200 : 0;
        EditorCol.Width = showEditor ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        PreviewCol.MinWidth = showPreview ? 200 : 0;
        PreviewCol.Width = showPreview ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
    }

    private void OnTogglePreviewClick(object sender, RoutedEventArgs e)
    {
        if (!ViewModel.IsPreviewVisible && !ViewModel.IsEditorVisible) return;
        ViewModel.TogglePreviewCommand.Execute(null);
        BtnTogglePreview.IsChecked = ViewModel.IsPreviewVisible;
        UpdatePanelVisibility();
    }

    private void OnToggleEditorClick(object sender, RoutedEventArgs e)
    {
        if (!ViewModel.IsEditorVisible && !ViewModel.IsPreviewVisible) return;
        ViewModel.ToggleEditorCommand.Execute(null);
        BtnToggleEditor.IsChecked = ViewModel.IsEditorVisible;
        UpdatePanelVisibility();
    }

    private void OnInsertMarkdown(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is string token)
            ViewModel.InsertMarkdownCommand.Execute(token);
    }

    private async void OnInsertLocalImage(object sender, RoutedEventArgs e)
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var path = await _imagePicker.PickImageAsync(hwnd);
        if (path is null) return;

        var imageRef = await ViewModel.CopyImageAsync(path);
        if (!string.IsNullOrEmpty(imageRef))
            ViewModel.InsertMarkdownCommand.Execute($"LocalImage:{imageRef}");
    }

    private async void OnInsertDiagram(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not string diagramType) return;
        var markdown = await Dialogs.DiagramDialog.ShowAsync(Content.XamlRoot, diagramType);
        if (markdown is not null)
            ViewModel.InsertMarkdownCommand.Execute($"Diagram:{markdown}");
    }

    private async void OnImportFile(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        picker.ViewMode = PickerViewMode.List;
        picker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
        picker.FileTypeFilter.Add(".md");
        picker.FileTypeFilter.Add(".txt");
        picker.FileTypeFilter.Add(".markdown");

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

        var file = await picker.PickSingleFileAsync();
        if (file is null) return;

        try
        {
            await ViewModel.ImportFileAsync(file.Path);
        }
        catch (Exception ex)
        {
            var dialog = new ContentDialog
            {
                Title = "导入失败",
                Content = $"无法导入文件: {ex.Message}",
                CloseButtonText = "确定",
                XamlRoot = Content.XamlRoot
            };
            await dialog.ShowAsync();
        }
    }

    private async void OnExport(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedNote is null) return;
        var mdStyle = App.Services.GetRequiredService<ISettingsService>().Settings.MdStyle;
        await Dialogs.ExportDialog.ShowAndExportAsync(Content.XamlRoot, ViewModel.SelectedNote, mdStyle);
    }

    private void OnEditorDragOver(object sender, DragEventArgs e)
    {
        if (e.DataView.Contains(Windows.ApplicationModel.DataTransfer.StandardDataFormats.StorageItems))
        {
            e.AcceptedOperation = Windows.ApplicationModel.DataTransfer.DataPackageOperation.Copy;
        }
    }

    private async void OnEditorDrop(object sender, DragEventArgs e)
    {
        var items = await e.DataView.GetStorageItemsAsync();
        foreach (var item in items)
        {
            if (item is Windows.Storage.StorageFile file)
            {
                var ext = file.FileType.ToLowerInvariant();
                if (ext == ".md" || ext == ".txt" || ext == ".markdown")
                {
                    try { await ViewModel.ImportFileAsync(file.Path); } catch { }
                    return;
                }
                if (ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".gif" || ext == ".bmp" || ext == ".webp")
                {
                    var imageRef = await ViewModel.CopyImageAsync(file.Path);
                    if (!string.IsNullOrEmpty(imageRef))
                        ViewModel.InsertMarkdownCommand.Execute($"LocalImage:{imageRef}");
                    return;
                }
            }
        }
    }

    private void OnWindowKeyDown(object? sender, KeyRoutedEventArgs e)
    {
        var ctrl = Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Control);
        if (!ctrl.HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down)) return;

        switch (e.OriginalKey)
        {
            case Windows.System.VirtualKey.N:
                e.Handled = true;
                ViewModel.CreateNoteCommand.Execute(null);
                break;
            case Windows.System.VirtualKey.S:
                e.Handled = true;
                _ = ForceSaveAsync();
                break;
            case Windows.System.VirtualKey.F:
                e.Handled = true;
                ShowFindReplace();
                break;
        }
    }

    private async Task ForceSaveAsync()
    {
        if (ViewModel.SelectedNote is not null)
            await App.Services.GetRequiredService<INoteService>().SaveAsync(ViewModel.SelectedNote);
    }

    private void ShowFindReplace()
    {
        FindReplaceBar.Visibility = Visibility.Visible;
        FindBox.Focus(FocusState.Programmatic);
    }

    private void OnCloseFindReplace(object sender, RoutedEventArgs e)
    {
        FindReplaceBar.Visibility = Visibility.Collapsed;
    }

    private void OnFindBoxKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Enter)
        {
            e.Handled = true;
            OnFindClick(null, null);
        }
    }

    private void OnFindClick(object? sender, RoutedEventArgs? e)
    {
        if (string.IsNullOrEmpty(FindBox.Text) || EditorTextBox is null) return;
        var text = EditorTextBox.Text;
        var query = FindBox.Text;
        var startIdx = EditorTextBox.SelectionStart + EditorTextBox.SelectionLength;
        if (startIdx >= text.Length) startIdx = 0;
        var idx = text.IndexOf(query, startIdx, StringComparison.OrdinalIgnoreCase);
        if (idx < 0) idx = text.IndexOf(query, 0, StringComparison.OrdinalIgnoreCase);
        if (idx >= 0)
        {
            EditorTextBox.Select(idx, query.Length);
            EditorTextBox.Focus(FocusState.Programmatic);
        }
    }

    private void OnReplaceClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(FindBox.Text) || EditorTextBox is null) return;
        if (EditorTextBox.SelectedText.Equals(FindBox.Text, StringComparison.OrdinalIgnoreCase))
        {
            var pos = EditorTextBox.SelectionStart;
            EditorTextBox.Text = EditorTextBox.Text.Remove(pos, EditorTextBox.SelectionLength).Insert(pos, ReplaceBox.Text);
            EditorTextBox.Select(pos, ReplaceBox.Text.Length);
        }
        OnFindClick(null, null);
    }

    private void OnReplaceAllClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(FindBox.Text) || EditorTextBox is null) return;
        EditorTextBox.Text = EditorTextBox.Text.Replace(FindBox.Text, ReplaceBox.Text, StringComparison.OrdinalIgnoreCase);
    }

    #region Sync Scroll

    private ScrollViewer? _editorScrollViewer;
    private long _lastSyncTick;
    private double _lastSyncRatio = -1;
    private const long SyncCooldownMs = 80;

    private void OnSyncScrollToggle(object sender, RoutedEventArgs e)
    {
        _syncScroll = BtnSyncScroll.IsChecked ?? false;
        if (_syncScroll) HookEditorScrollViewer();
    }

    private void HookEditorScrollViewer()
    {
        if (_editorScrollViewer is not null) return;
        _editorScrollViewer = FindScrollViewer(EditorTextBox);
        if (_editorScrollViewer is not null)
            _editorScrollViewer.ViewChanged += OnEditorScrollChanged;
    }

    private static ScrollViewer? FindScrollViewer(DependencyObject parent)
    {
        if (parent is ScrollViewer sv) return sv;
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            var result = FindScrollViewer(child);
            if (result is not null) return result;
        }
        return null;
    }

    private void InjectRatioScrollListener()
    {
        if (PreviewWebView.CoreWebView2 is null) return;
        _ = PreviewWebView.CoreWebView2.ExecuteScriptAsync(
            "window.addEventListener('scroll',function(){" +
            "var sh=document.documentElement.scrollHeight-document.documentElement.clientHeight;" +
            "if(sh<=0)return;" +
            "var r=(document.documentElement.scrollTop||document.body.scrollTop)/sh;" +
            "window.chrome.webview.postMessage('sr:'+r.toFixed(4));" +
            "},{passive:true});");
    }

    private void OnEditorScrollChanged(object? sender, ScrollViewerViewChangedEventArgs e)
    {
        if (!_syncScroll) return;
        if (Environment.TickCount64 - _lastSyncTick < SyncCooldownMs) return;
        if (_editorScrollViewer is null) return;

        var scrollable = _editorScrollViewer.ScrollableHeight;
        if (scrollable <= 0) return;

        var ratio = _editorScrollViewer.VerticalOffset / scrollable;
        if (Math.Abs(ratio - _lastSyncRatio) < 0.002) return;
        _lastSyncRatio = ratio;
        _lastSyncTick = Environment.TickCount64;

        if (PreviewWebView.CoreWebView2 is not null)
        {
            var jsRatio = ratio.ToString("F4", System.Globalization.CultureInfo.InvariantCulture);
            _ = PreviewWebView.CoreWebView2.ExecuteScriptAsync(
                $"(function(){{var sh=document.documentElement.scrollHeight-document.documentElement.clientHeight;if(sh<=0)return;document.documentElement.scrollTop={jsRatio}*sh;}})();");
        }
    }

    private void OnWebViewMessageReceived(Microsoft.Web.WebView2.Core.CoreWebView2 sender, Microsoft.Web.WebView2.Core.CoreWebView2WebMessageReceivedEventArgs args)
    {
        if (!_syncScroll) return;
        if (Environment.TickCount64 - _lastSyncTick < SyncCooldownMs) return;
        try
        {
            var msg = args.TryGetWebMessageAsString();
            if (!msg.StartsWith("sr:")) return;
            if (!double.TryParse(msg[3..], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ratio)) return;
            if (Math.Abs(ratio - _lastSyncRatio) < 0.002) return;
            _lastSyncRatio = ratio;
            _lastSyncTick = Environment.TickCount64;

            if (_editorScrollViewer is null) return;
            var scrollable = _editorScrollViewer.ScrollableHeight;
            if (scrollable <= 0) return;
            _editorScrollViewer.ChangeView(null, scrollable * ratio, null, true);
        }
        catch { }
    }

    #endregion

    private void OnInsertMarkdownRequested(string token)
    {
        if (EditorTextBox is null) return;

        if (token.StartsWith("LocalImage:"))
        {
            var imageRef = token["LocalImage:".Length..];
            var fileName = imageRef.Replace("local-image:", "");
            var markdown = $"\n![{fileName}]({imageRef})\n";
            EditorTextBox.Text = EditorTextBox.Text.Insert(EditorTextBox.SelectionStart, markdown);
            EditorTextBox.SelectionStart += markdown.Length;
            EditorTextBox.Focus(FocusState.Programmatic);
            return;
        }

        if (token.StartsWith("Diagram:"))
        {
            var markdown = token["Diagram:".Length..];
            EditorTextBox.Text = EditorTextBox.Text.Insert(EditorTextBox.SelectionStart, markdown);
            EditorTextBox.SelectionStart += markdown.Length;
            EditorTextBox.Focus(FocusState.Programmatic);
            return;
        }

        var (prefix, suffix) = GetMarkdownSnippet(token);
        var currentText = EditorTextBox.Text;
        var caretPos = EditorTextBox.SelectionStart;
        var selectionLength = EditorTextBox.SelectionLength;

        var selectedText = selectionLength > 0
            ? currentText.Substring(caretPos, selectionLength)
            : string.Empty;

        var insertText = prefix + selectedText + suffix;
        var newText = currentText.Remove(caretPos, selectionLength).Insert(caretPos, insertText);
        EditorTextBox.Text = newText;

        EditorTextBox.SelectionStart = selectedText.Length > 0
            ? caretPos + prefix.Length
            : caretPos + prefix.Length;
        EditorTextBox.SelectionLength = selectedText.Length > 0
            ? selectedText.Length
            : 0;

        EditorTextBox.Focus(FocusState.Programmatic);
    }

    private static (string prefix, string suffix) GetMarkdownSnippet(string token) => token switch
    {
        "H1" => ("# ", ""),
        "H2" => ("## ", ""),
        "H3" => ("### ", ""),
        "Bold" => ("**", "**"),
        "Italic" => ("*", "*"),
        "Strikethrough" => ("~~", "~~"),
        "Code" => ("`", "`"),
        "CodeBlock" => ("\n```\n", "\n```\n"),
        "UnorderedList" => ("- ", ""),
        "OrderedList" => ("1. ", ""),
        "Quote" => ("> ", ""),
        "Link" => ("[", "](url)"),
        "Image" => ("![alt](", ")"),
        "Table" => ("\n| 标题 | 标题 |\n| ------ | ------ |\n| 内容 | 内容 |\n", ""),
        "Divider" => ("\n---\n", ""),
        "HtmlBlock" => ("\n<div>\n", "\n</div>\n"),
        _ => ("", "")
    };
}