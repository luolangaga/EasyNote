using EasyNote.Models;
using EasyNote.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.Storage.Pickers;

namespace EasyNote.Pages;

public sealed partial class SettingsPage : Page
{
    private List<FolderModel>? _folders;
    private bool _recordingHotKey;

    public SettingsPage()
    {
        InitializeComponent();
        LoadSettings();
    }

    private async void LoadSettings()
    {
        var noteService = App.Services.GetRequiredService<INoteService>();
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        var settings = settingsService.Settings;

        StoragePathText.Text = noteService.GetStoragePath();

        var version = typeof(App).Assembly.GetName().Version?.ToString() ?? "1.0.0.0";
        VersionText.Text = $"版本 {version}";

        MinimizeToTrayToggle.IsOn = settings.MinimizeToTray;
        AutoStartToggle.IsOn = settings.AutoStart;

        AppThemeCombo.SelectedIndex = settings.AppTheme;

        switch (settings.MdStyle)
        {
            case MdStyle.GitHub: MdStyleCombo.SelectedIndex = 0; break;
            case MdStyle.Fresh: MdStyleCombo.SelectedIndex = 1; break;
            case MdStyle.Classic: MdStyleCombo.SelectedIndex = 2; break;
        }

        MainWindowBgBox.Text = settings.MainWindowBackground;
        QuickNoteBgBox.Text = settings.QuickNoteBackground;

        SortModeCombo.SelectedIndex = ((App)App.Current).MainWindowRef.ViewModel.SortMode switch
        {
            NoteSortMode.CreatedTime => 1,
            NoteSortMode.Title => 2,
            _ => 0
        };

        switch (settings.QuickNoteSaveMode)
        {
            case QuickNoteSaveMode.Ask: QuickNoteSaveModeCombo.SelectedIndex = 0; break;
            case QuickNoteSaveMode.SaveToDefault: QuickNoteSaveModeCombo.SelectedIndex = 1; break;
            case QuickNoteSaveMode.Discard: QuickNoteSaveModeCombo.SelectedIndex = 2; break;
        }

        try
        {
            _folders = [.. (await noteService.LoadFoldersAsync())];
            FolderCountText.Text = $"分组: {_folders.Count}";
            DefaultFolderCombo.Items.Clear();
            foreach (var f in _folders)
                DefaultFolderCombo.Items.Add(f.Name);
            if (_folders.Count > 0)
            {
                var defaultIdx = _folders.Select((f, i) => (f, i)).FirstOrDefault(x => x.f.Id == settings.QuickNoteDefaultFolderId).i;
                DefaultFolderCombo.SelectedIndex = defaultIdx >= 0 ? defaultIdx : 0;
            }
        }
        catch
        {
            FolderCountText.Text = "分组: 0";
        }

        HotKeyBox.Text = settings.QuickNoteHotKey.DisplayText;
        QuickNoteWidthBox.Text = settings.QuickNoteWidth.ToString();
        QuickNoteHeightBox.Text = settings.QuickNoteHeight.ToString();

        try
        {
            var notes = Directory.GetFiles(Path.Combine(noteService.GetStoragePath(), "notes"), "*.md");
            NoteCountText.Text = $"笔记: {notes.Length}";
        }
        catch
        {
            NoteCountText.Text = "笔记: 0";
        }

        try
        {
            var images = Directory.GetFiles(Path.Combine(noteService.GetStoragePath(), "images"));
            ImageCountText.Text = $"图片: {images.Length}";
        }
        catch
        {
            ImageCountText.Text = "图片: 0";
        }

        try
        {
            var trash = await noteService.LoadTrashAsync();
            TrashCountText.Text = $"回收站: {trash.Count} 条笔记";
        }
        catch
        {
            TrashCountText.Text = "回收站: 0 条笔记";
        }

        BuildDependenciesList();
    }

    private async void OnMinimizeToTrayToggled(object sender, RoutedEventArgs e)
    {
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        settingsService.Settings.MinimizeToTray = MinimizeToTrayToggle.IsOn;
        await settingsService.SaveAsync();
    }

    private async void OnAutoStartToggled(object sender, RoutedEventArgs e)
    {
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        var trayService = App.Services.GetRequiredService<ITrayService>();
        settingsService.Settings.AutoStart = AutoStartToggle.IsOn;
        trayService.UpdateAutoStart(AutoStartToggle.IsOn);
        await settingsService.SaveAsync();
    }

    private async void OnAppThemeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AppThemeCombo.SelectedItem is not ComboBoxItem item) return;
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        settingsService.Settings.AppTheme = item.Tag?.ToString() switch
        {
            "1" => 1,
            "2" => 2,
            _ => 0
        };
        await settingsService.SaveAsync();
        ApplyTheme(settingsService.Settings.AppTheme);
    }

    internal static void ApplyTheme(int theme)
    {
        if (App.Current is App app)
        {
            if (theme == 1)
                app.RequestedTheme = ApplicationTheme.Light;
            else if (theme == 2)
                app.RequestedTheme = ApplicationTheme.Dark;
        }
    }

    private async void OnMdStyleChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MdStyleCombo.SelectedItem is not ComboBoxItem item) return;
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        settingsService.Settings.MdStyle = item.Tag?.ToString() switch
        {
            "Fresh" => MdStyle.Fresh,
            "Classic" => MdStyle.Classic,
            _ => MdStyle.GitHub
        };
        await settingsService.SaveAsync();
        RefreshPreview();
    }

    private async void OnSortModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SortModeCombo.SelectedItem is not ComboBoxItem item) return;
        var vm = ((App)App.Current).MainWindowRef.ViewModel;
        vm.SortMode = item.Tag?.ToString() switch
        {
            "CreatedTime" => NoteSortMode.CreatedTime,
            "Title" => NoteSortMode.Title,
            _ => NoteSortMode.UpdatedTime
        };
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        await settingsService.SaveAsync();
    }

    private async void OnPickMainWindowBg(object sender, RoutedEventArgs e)
    {
        var path = await PickImageFileAsync();
        if (path is null) return;
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        settingsService.Settings.MainWindowBackground = path;
        MainWindowBgBox.Text = path;
        await settingsService.SaveAsync();
        ((App)App.Current).MainWindowRef.ApplyMainWindowBackground();
    }

    private async void OnClearMainWindowBg(object sender, RoutedEventArgs e)
    {
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        settingsService.Settings.MainWindowBackground = string.Empty;
        MainWindowBgBox.Text = string.Empty;
        await settingsService.SaveAsync();
        ((App)App.Current).MainWindowRef.ApplyMainWindowBackground();
    }

    private async void OnPickQuickNoteBg(object sender, RoutedEventArgs e)
    {
        var path = await PickImageFileAsync();
        if (path is null) return;
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        settingsService.Settings.QuickNoteBackground = path;
        QuickNoteBgBox.Text = path;
        await settingsService.SaveAsync();
    }

    private async void OnClearQuickNoteBg(object sender, RoutedEventArgs e)
    {
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        settingsService.Settings.QuickNoteBackground = string.Empty;
        QuickNoteBgBox.Text = string.Empty;
        await settingsService.SaveAsync();
    }

    private static async Task<string?> PickImageFileAsync()
    {
        var picker = new FileOpenPicker();
        picker.ViewMode = PickerViewMode.Thumbnail;
        picker.SuggestedStartLocation = PickerLocationId.PicturesLibrary;
        picker.FileTypeFilter.Add(".jpg");
        picker.FileTypeFilter.Add(".jpeg");
        picker.FileTypeFilter.Add(".png");
        picker.FileTypeFilter.Add(".bmp");
        picker.FileTypeFilter.Add(".webp");

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(((App)App.Current).MainWindowRef);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

        var file = await picker.PickSingleFileAsync();
        return file?.Path;
    }

    private void RefreshPreview()
    {
        var vm = ((App)App.Current).MainWindowRef.ViewModel;
        if (!string.IsNullOrEmpty(vm.PreviewHtml))
            ((App)App.Current).MainWindowRef.UpdatePreview(vm.PreviewHtml);
    }

    private async void OnQuickNoteSaveModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (QuickNoteSaveModeCombo.SelectedItem is not ComboBoxItem item) return;
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        var tag = item.Tag?.ToString() ?? "Ask";
        settingsService.Settings.QuickNoteSaveMode = tag switch
        {
            "SaveToDefault" => QuickNoteSaveMode.SaveToDefault,
            "Discard" => QuickNoteSaveMode.Discard,
            _ => QuickNoteSaveMode.Ask
        };
        DefaultFolderPanel.Visibility = tag == "SaveToDefault" ? Visibility.Visible : Visibility.Collapsed;
        await settingsService.SaveAsync();
    }

    private async void OnDefaultFolderChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_folders is null || DefaultFolderCombo.SelectedIndex < 0) return;
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        settingsService.Settings.QuickNoteDefaultFolderId = _folders[DefaultFolderCombo.SelectedIndex].Id;
        await settingsService.SaveAsync();
    }

    private void OnRecordHotKey(object sender, RoutedEventArgs e)
    {
        _recordingHotKey = true;
        HotKeyBox.Text = "请按下快捷键...";
        HotKeyBox.Focus(FocusState.Programmatic);
        RecordHotKeyButton.Content = "等待...";
    }

    private async void OnResetHotKey(object sender, RoutedEventArgs e)
    {
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        settingsService.Settings.QuickNoteHotKey = new HotKeyConfig();
        HotKeyBox.Text = settingsService.Settings.QuickNoteHotKey.DisplayText;
        await settingsService.SaveAsync();
        ApplyHotKey();
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        if (!_recordingHotKey) return;

        var vk = (uint)KeyToVk(e.OriginalKey);
        if (vk == 0) return;

        uint modifiers = 0;
        var ctrl = Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Control);
        var alt = Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Menu);
        var shift = Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Shift);
        if (ctrl.HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down)) modifiers |= 0x0002;
        if (alt.HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down)) modifiers |= 0x0001;
        if (shift.HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down)) modifiers |= 0x0004;

        if (modifiers == 0) modifiers = 0x0002;

        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        settingsService.Settings.QuickNoteHotKey = new HotKeyConfig { Modifiers = modifiers, Key = vk };
        HotKeyBox.Text = settingsService.Settings.QuickNoteHotKey.DisplayText;

        _recordingHotKey = false;
        RecordHotKeyButton.Content = "录制";
        e.Handled = true;

        _ = SaveAndApplyHotKey(settingsService);
    }

    private async Task SaveAndApplyHotKey(ISettingsService settingsService)
    {
        await settingsService.SaveAsync();
        ApplyHotKey();
    }

    private void ApplyHotKey()
    {
        var trayService = App.Services.GetRequiredService<ITrayService>();
        trayService.ReRegisterHotKey();
    }

    private void OnHotKeyBoxFocus(object sender, RoutedEventArgs e)
    {
        if (_recordingHotKey) return;
    }

    private static int KeyToVk(Windows.System.VirtualKey key)
    {
        return key switch
        {
            >= Windows.System.VirtualKey.Number0 and <= Windows.System.VirtualKey.Number9 => (int)key,
            >= Windows.System.VirtualKey.A and <= Windows.System.VirtualKey.Z => (int)key,
            >= Windows.System.VirtualKey.F1 and <= Windows.System.VirtualKey.F12 => (int)key,
            Windows.System.VirtualKey.Space => 0x20,
            Windows.System.VirtualKey.Enter => 0x0D,
            Windows.System.VirtualKey.Escape => 0x1B,
            Windows.System.VirtualKey.Insert => 0x2D,
            Windows.System.VirtualKey.Delete => 0x2E,
            Windows.System.VirtualKey.Home => 0x24,
            Windows.System.VirtualKey.End => 0x23,
            Windows.System.VirtualKey.PageUp => 0x21,
            Windows.System.VirtualKey.PageDown => 0x22,
            _ => 0
        };
    }

    private async void OnQuickNoteSizeChanged(object sender, RoutedEventArgs e)
    {
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        if (int.TryParse(QuickNoteWidthBox.Text, out var w) && w >= 200 && w <= 1200)
            settingsService.Settings.QuickNoteWidth = w;
        if (int.TryParse(QuickNoteHeightBox.Text, out var h) && h >= 200 && h <= 1200)
            settingsService.Settings.QuickNoteHeight = h;
        await settingsService.SaveAsync();
    }

    private void BuildDependenciesList()
    {
        var deps = new (string Name, string Version, string License, string Description)[]
        {
            ("CommunityToolkit.Mvvm", "8.4.0", "MIT", "MVVM 工具包，提供 ObservableObject、RelayCommand 等"),
            ("Markdig", "0.39.1", "BSD-2-Clause", "高性能 Markdown 转 HTML 解析器"),
            ("Microsoft.Extensions.DependencyInjection", "9.0.5", "MIT", ".NET 依赖注入框架"),
            ("Microsoft.WindowsAppSDK", "1.8.260317003", "MIT", "Windows App SDK / WinUI 3 框架"),
            ("Microsoft.Windows.SDK.BuildTools", "10.0.26100.7705", "MIT", "Windows SDK 构建工具"),
            ("WebView2", "系统内置", "Microsoft SL", "Chromium 内核嵌入式浏览器控件"),
        };

        foreach (var dep in deps)
        {
            var border = new Border
            {
                Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["ControlFillColorSecondaryBrush"],
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(12, 8, 12, 8)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel();
            left.Children.Add(new TextBlock
            {
                Text = dep.Name,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                FontSize = 13
            });
            left.Children.Add(new TextBlock
            {
                Text = dep.Description,
                FontSize = 11,
                Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxLines = 1
            });

            var right = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                VerticalAlignment = VerticalAlignment.Center
            };
            right.Children.Add(new TextBlock
            {
                Text = dep.Version,
                FontSize = 11,
                Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorTertiaryBrush"],
                VerticalAlignment = VerticalAlignment.Center
            });
            var badge = new Border
            {
                Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SubtleFillColorSecondaryBrush"],
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 2, 6, 2)
            };
            badge.Child = new TextBlock
            {
                Text = dep.License,
                FontSize = 10,
                Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"]
            };
            right.Children.Add(badge);

            Grid.SetColumn(left, 0);
            Grid.SetColumn(right, 1);
            grid.Children.Add(left);
            grid.Children.Add(right);

            border.Child = grid;
            DependenciesPanel.Children.Add(border);
        }
    }

    private void OnOpenStorageFolder(object sender, RoutedEventArgs e)
    {
        var noteService = App.Services.GetRequiredService<INoteService>();
        var path = noteService.GetStoragePath();
        try
        {
            System.Diagnostics.Process.Start("explorer.exe", path);
        }
        catch { }
    }

    private void OnBackClick(object sender, RoutedEventArgs e)
    {
        ((App)App.Current).MainWindowRef.NavigateBackFromSettings();
    }

    private async void OnManageTrash(object sender, RoutedEventArgs e)
    {
        await ShowTrashDialogAsync();
    }

    private async Task ShowTrashDialogAsync()
    {
        var noteService = App.Services.GetRequiredService<INoteService>();
        var trash = await noteService.LoadTrashAsync();

        var panel = new StackPanel { Spacing = 12 };

        if (trash.Count == 0)
        {
            panel.Children.Add(new TextBlock { Text = "回收站为空" });
        }
        else
        {
            panel.Children.Add(new TextBlock { Text = $"回收站中有 {trash.Count} 条笔记" });
            var list = new ListView { MaxHeight = 300 };
            foreach (var note in trash)
            {
                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var info = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
                info.Children.Add(new TextBlock { Text = note.Title, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
                info.Children.Add(new TextBlock
                {
                    Text = note.UpdatedAt.ToString("yyyy-MM-dd"),
                    FontSize = 11,
                    Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorTertiaryBrush"],
                    VerticalAlignment = VerticalAlignment.Center
                });
                Grid.SetColumn(info, 0);
                row.Children.Add(info);

                var restoreBtn = new Button
                {
                    Content = "恢复",
                    Padding = new Thickness(8, 2, 8, 2),
                    FontSize = 12,
                    Tag = note.Id
                };
                restoreBtn.Click += OnRestoreTrashItem;
                Grid.SetColumn(restoreBtn, 1);
                row.Children.Add(restoreBtn);

                var deleteBtn = new Button
                {
                    Content = "彻底删除",
                    Padding = new Thickness(8, 2, 8, 2),
                    FontSize = 12,
                    Tag = note.Id,
                    Margin = new Thickness(4, 0, 0, 0)
                };
                deleteBtn.Click += OnPermanentDeleteTrashItem;
                Grid.SetColumn(deleteBtn, 2);
                row.Children.Add(deleteBtn);

                list.Items.Add(row);
            }
            panel.Children.Add(list);
        }

        var dialog = new ContentDialog
        {
            Title = "回收站",
            Content = panel,
            PrimaryButtonText = "清空回收站",
            SecondaryButtonText = "关闭",
            DefaultButton = ContentDialogButton.Secondary,
            XamlRoot = XamlRoot
        };

        if (trash.Count == 0) dialog.IsPrimaryButtonEnabled = false;

        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Primary)
        {
            await noteService.EmptyTrashAsync();
        }
    }

    private async void OnRestoreTrashItem(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not Guid noteId) return;
        var noteService = App.Services.GetRequiredService<INoteService>();
        await noteService.RestoreFromTrashAsync(noteId);
    }

    private async void OnPermanentDeleteTrashItem(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not Guid noteId) return;
        var noteService = App.Services.GetRequiredService<INoteService>();
        await noteService.PermanentDeleteAsync(noteId);
    }
}
