using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.Input;
using EasyNote.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace EasyNote.Controls;

public sealed class MoveNoteEventArgs : EventArgs
{
    public NoteModel Note { get; init; } = null!;
    public string TargetFolderId { get; init; } = string.Empty;
}

public sealed partial class NoteListControl : UserControl
{
    public event EventHandler<NoteModel>? DeleteNoteRequested;
    public event EventHandler<NoteModel>? RenameNoteRequested;
    public event EventHandler<NoteModel>? PinNoteRequested;
    public event EventHandler<MoveNoteEventArgs>? MoveNoteRequested;
    public event EventHandler<string>? AddFolderRequested;
    public event EventHandler<string>? TagSelected;
    public event EventHandler? SettingsRequested;

    public static readonly DependencyProperty NotesProperty =
        DependencyProperty.Register(nameof(Notes), typeof(ObservableCollection<NoteModel>), typeof(NoteListControl), new PropertyMetadata(null));

    public static readonly DependencyProperty SelectedNoteProperty =
        DependencyProperty.Register(nameof(SelectedNote), typeof(NoteModel), typeof(NoteListControl), new PropertyMetadata(null, OnSelectedNoteChanged));

    public static readonly DependencyProperty AddNoteCommandProperty =
        DependencyProperty.Register(nameof(AddNoteCommand), typeof(IRelayCommand), typeof(NoteListControl), new PropertyMetadata(null));

    public static readonly DependencyProperty FoldersProperty =
        DependencyProperty.Register(nameof(Folders), typeof(ObservableCollection<FolderModel>), typeof(NoteListControl), new PropertyMetadata(null));

    public static readonly DependencyProperty SelectedFolderProperty =
        DependencyProperty.Register(nameof(SelectedFolder), typeof(FolderModel), typeof(NoteListControl), new PropertyMetadata(null));

    public static readonly DependencyProperty AllTagsProperty =
        DependencyProperty.Register(nameof(AllTags), typeof(ObservableCollection<string>), typeof(NoteListControl), new PropertyMetadata(null, OnAllTagsChanged));

    public static readonly DependencyProperty SearchQueryProperty =
        DependencyProperty.Register(nameof(SearchQuery), typeof(string), typeof(NoteListControl), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DoSearchCommandProperty =
        DependencyProperty.Register(nameof(DoSearchCommand), typeof(IRelayCommand), typeof(NoteListControl), new PropertyMetadata(null));

    public static readonly DependencyProperty TreeNodesProperty =
        DependencyProperty.Register(nameof(TreeNodes), typeof(ObservableCollection<TreeFolderNode>), typeof(NoteListControl), new PropertyMetadata(null, OnTreeNodesChanged));

    public ObservableCollection<NoteModel> Notes
    {
        get => (ObservableCollection<NoteModel>)GetValue(NotesProperty);
        set => SetValue(NotesProperty, value);
    }

    public NoteModel SelectedNote
    {
        get => (NoteModel)GetValue(SelectedNoteProperty);
        set => SetValue(SelectedNoteProperty, value);
    }

    public IRelayCommand AddNoteCommand
    {
        get => (IRelayCommand)GetValue(AddNoteCommandProperty);
        set => SetValue(AddNoteCommandProperty, value);
    }

    public ObservableCollection<FolderModel> Folders
    {
        get => (ObservableCollection<FolderModel>)GetValue(FoldersProperty);
        set => SetValue(FoldersProperty, value);
    }

    public FolderModel SelectedFolder
    {
        get => (FolderModel)GetValue(SelectedFolderProperty);
        set => SetValue(SelectedFolderProperty, value);
    }

    public ObservableCollection<string> AllTags
    {
        get => (ObservableCollection<string>)GetValue(AllTagsProperty);
        set => SetValue(AllTagsProperty, value);
    }

    public string SearchQuery
    {
        get => (string)GetValue(SearchQueryProperty);
        set => SetValue(SearchQueryProperty, value);
    }

    public IRelayCommand DoSearchCommand
    {
        get => (IRelayCommand)GetValue(DoSearchCommandProperty);
        set => SetValue(DoSearchCommandProperty, value);
    }

    public ObservableCollection<TreeFolderNode> TreeNodes
    {
        get => (ObservableCollection<TreeFolderNode>)GetValue(TreeNodesProperty);
        set => SetValue(TreeNodesProperty, value);
    }

    private bool _suppressSelectionSync;
    private MenuFlyout? _noteContextMenu;
    private MenuFlyout? _folderContextMenu;

    public NoteListControl()
    {
        InitializeComponent();
        CreateContextMenus();
    }

    private void CreateContextMenus()
    {
        _noteContextMenu = new MenuFlyout();
        _noteContextMenu.Items.Add(new MenuFlyoutItem { Text = "置顶/取消置顶", Icon = new FontIcon { Glyph = "\uE718" } });
        _noteContextMenu.Items.Add(new MenuFlyoutItem { Text = "重命名", Icon = new FontIcon { Glyph = "\uE70F" } });
        _noteContextMenu.Items.Add(new MenuFlyoutItem { Text = "删除", Icon = new FontIcon { Glyph = "\uE74D" } });
        ((MenuFlyoutItem)_noteContextMenu.Items[0]).Click += OnPinNoteClick;
        ((MenuFlyoutItem)_noteContextMenu.Items[1]).Click += OnRenameNoteClick;
        ((MenuFlyoutItem)_noteContextMenu.Items[2]).Click += OnDeleteNoteClick;

        _folderContextMenu = new MenuFlyout();
        _folderContextMenu.Items.Add(new MenuFlyoutItem { Text = "重命名", Icon = new FontIcon { Glyph = "\uE70F" } });
        _folderContextMenu.Items.Add(new MenuFlyoutItem { Text = "删除", Icon = new FontIcon { Glyph = "\uE74D" } });
        ((MenuFlyoutItem)_folderContextMenu.Items[0]).Click += OnRenameFolderClick;
        ((MenuFlyoutItem)_folderContextMenu.Items[1]).Click += OnDeleteFolderClick;
    }

    private static void OnSelectedNoteChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (NoteListControl)d;
        if (ctrl._suppressSelectionSync) return;
        if (e.NewValue is NoteModel note)
            ctrl.TrySelectNoteInTree(note);
    }

    private static void OnTreeNodesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (NoteListControl)d;
        if (e.OldValue is ObservableCollection<TreeFolderNode> oldCol)
            oldCol.CollectionChanged -= ctrl.OnTreeNodesCollectionChanged;
        if (e.NewValue is ObservableCollection<TreeFolderNode> newCol)
            newCol.CollectionChanged += ctrl.OnTreeNodesCollectionChanged;
        ctrl.RebuildTreeUI();
    }

    private void OnTreeNodesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RebuildTreeUI();
    }

    private static void OnAllTagsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (NoteListControl)d;
        ctrl.RebuildTagsUI();
    }

    private void RebuildTagsUI()
    {
        TagsPanel.Items.Clear();
        if (AllTags is null) return;
        foreach (var tag in AllTags)
        {
            var btn = new Button
            {
                Content = tag,
                Padding = new Thickness(6, 2, 6, 2),
                FontSize = 11,
                Tag = tag
            };
            btn.Click += OnTagClick;
            TagsPanel.Items.Add(btn);
        }
    }

    private void RebuildTreeUI()
    {
        NoteTree.RootNodes.Clear();
        if (TreeNodes is null) return;

        foreach (var folderNode in TreeNodes)
        {
            var folderTreeNode = new TreeViewNode
            {
                Content = folderNode.Folder,
                IsExpanded = true
            };

            foreach (var note in folderNode.Notes)
            {
                var noteNode = new TreeViewNode { Content = note };
                folderTreeNode.Children.Add(noteNode);
            }

            NoteTree.RootNodes.Add(folderTreeNode);
        }

        if (SelectedNote is not null)
            TrySelectNoteInTree(SelectedNote);

        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, WireRightTapOnTreeItems);
    }

    private void WireRightTapOnTreeItems()
    {
        for (int i = 0; i < NoteTree.RootNodes.Count; i++)
        {
            var container = NoteTree.ContainerFromNode(NoteTree.RootNodes[i]);
            if (container is TreeViewItem folderItem)
            {
                folderItem.RightTapped -= OnFolderItemRightTapped;
                folderItem.RightTapped += OnFolderItemRightTapped;
            }

            foreach (TreeViewNode child in NoteTree.RootNodes[i].Children)
            {
                var childContainer = NoteTree.ContainerFromNode(child);
                if (childContainer is TreeViewItem noteItem)
                {
                    noteItem.RightTapped -= OnNoteItemRightTapped;
                    noteItem.RightTapped += OnNoteItemRightTapped;
                }
            }
        }
    }

    private void TrySelectNoteInTree(NoteModel note)
    {
        try
        {
            foreach (var rootNode in NoteTree.RootNodes)
            {
                foreach (var child in rootNode.Children)
                {
                    if (child.Content is NoteModel n && n.Id == note.Id)
                    {
                        _suppressSelectionSync = true;
                        NoteTree.SelectedNode = child;
                        _suppressSelectionSync = false;
                        return;
                    }
                }
            }
        }
        catch { }
    }

    private void OnNoteTreeItemInvoked(TreeView sender, TreeViewItemInvokedEventArgs args)
    {
        if (args.InvokedItem is TreeViewNode node)
        {
            if (node.Content is NoteModel note)
            {
                _suppressSelectionSync = true;
                SelectedNote = note;
                _suppressSelectionSync = false;
            }
            else if (node.Content is FolderModel folder)
            {
                SelectedFolder = folder;
                node.IsExpanded = !node.IsExpanded;
            }
        }
    }

    private void OnNoteItemRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (sender is TreeViewItem item && _noteContextMenu is not null)
        {
            var node = NoteTree.NodeFromContainer(item);
            if (node is not null) NoteTree.SelectedNode = node;
            _noteContextMenu.ShowAt(item, e.GetPosition(item));
        }
    }

    private void OnFolderItemRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (sender is TreeViewItem item && _folderContextMenu is not null)
        {
            var node = NoteTree.NodeFromContainer(item);
            if (node?.Content is FolderModel folder && !folder.IsDefault)
            {
                if (node is not null) NoteTree.SelectedNode = node;
                _folderContextMenu.ShowAt(item, e.GetPosition(item));
            }
        }
    }

    private void OnDeleteNoteClick(object sender, RoutedEventArgs e)
    {
        if (NoteTree.SelectedNode?.Content is NoteModel note)
            DeleteNoteRequested?.Invoke(this, note);
    }

    private void OnPinNoteClick(object sender, RoutedEventArgs e)
    {
        if (NoteTree.SelectedNode?.Content is NoteModel note)
            PinNoteRequested?.Invoke(this, note);
    }

    private void OnRenameNoteClick(object sender, RoutedEventArgs e)
    {
        if (NoteTree.SelectedNode?.Content is NoteModel note)
            RenameNoteRequested?.Invoke(this, note);
    }

    private void OnAddNoteClick(object sender, RoutedEventArgs e)
    {
        if (AddNoteCommand?.CanExecute(null) == true)
            AddNoteCommand.Execute(null);
    }

    private async void OnAddFolderClick(object sender, RoutedEventArgs e)
    {
        var input = new TextBox { PlaceholderText = "输入分组名称", AcceptsReturn = false };
        var dialog = new ContentDialog
        {
            Title = "新建分组",
            Content = input,
            PrimaryButtonText = "创建",
            CloseButtonText = "取消",
            XamlRoot = XamlRoot
        };
        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(input.Text))
            AddFolderRequested?.Invoke(this, input.Text.Trim());
    }

    private async void OnRenameFolderClick(object sender, RoutedEventArgs e)
    {
        if (NoteTree.SelectedNode?.Content is FolderModel folder)
        {
            var input = new TextBox { Text = folder.Name, AcceptsReturn = false };
            var dialog = new ContentDialog
            {
                Title = "重命名分组",
                Content = input,
                PrimaryButtonText = "确定",
                CloseButtonText = "取消",
                XamlRoot = XamlRoot
            };
            var result = await dialog.ShowAsync();
            if (result == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(input.Text))
            {
                AddFolderRequested?.Invoke(this, $"__RENAME__|{folder.Id}|{input.Text.Trim()}");
            }
        }
    }

    private void OnDeleteFolderClick(object sender, RoutedEventArgs e)
    {
        if (NoteTree.SelectedNode?.Content is FolderModel folder)
        {
            AddFolderRequested?.Invoke(this, $"__DELETE__|{folder.Id}");
        }
    }

    private void OnSearchQuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        var query = args.QueryText?.Trim() ?? string.Empty;
        SearchQuery = query;
        if (DoSearchCommand?.CanExecute(query) == true)
            DoSearchCommand.Execute(query);
        TagSelected?.Invoke(this, query);
    }

    private void OnSearchTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
        {
            if (string.IsNullOrWhiteSpace(sender.Text))
            {
                SearchQuery = string.Empty;
                if (DoSearchCommand?.CanExecute(string.Empty) == true)
                    DoSearchCommand.Execute(string.Empty);
                TagSelected?.Invoke(this, string.Empty);
            }
        }
    }

    private void OnTagClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tag)
        {
            SearchQuery = tag;
            if (DoSearchCommand?.CanExecute(tag) == true)
                DoSearchCommand.Execute(tag);
            TagSelected?.Invoke(this, tag);
        }
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        SettingsRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnTreeDragItemsStarting(TreeView sender, TreeViewDragItemsStartingEventArgs args)
    {
        if (args.Items.Count == 1 && args.Items[0] is TreeViewNode node && node.Content is NoteModel note)
        {
            args.Data.Properties["DraggedNote"] = note;
            args.Data.Properties["SourceFolderId"] = note.FolderId;
        }
    }

    private void OnTreeDragItemsCompleted(TreeView sender, TreeViewDragItemsCompletedEventArgs args)
    {
        if (args.Items.Count == 0) return;
        if (args.Items[0] is not TreeViewNode draggedNode || draggedNode.Content is not NoteModel note) return;

        var newParent = draggedNode.Parent;
        if (newParent?.Content is FolderModel targetFolder && targetFolder.Id != note.FolderId)
        {
            MoveNoteRequested?.Invoke(this, new MoveNoteEventArgs { Note = note, TargetFolderId = targetFolder.Id });
        }
    }
}
