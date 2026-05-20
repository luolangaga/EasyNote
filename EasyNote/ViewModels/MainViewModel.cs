using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EasyNote.Models;
using EasyNote.Services;

#pragma warning disable MVVMTK0045

namespace EasyNote.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly INoteService _noteService;
    private readonly IMarkdownService _markdownService;
    private CancellationTokenSource? _saveCts;
    private CancellationTokenSource? _previewCts;

    public ObservableCollection<NoteModel> Notes { get; } = [];
    public ObservableCollection<FolderModel> Folders { get; } = [];
    public ObservableCollection<string> AllTags { get; } = [];
    public ObservableCollection<TreeFolderNode> TreeNodes { get; } = [];

    public MainViewModel(INoteService noteService, IMarkdownService markdownService)
    {
        _noteService = noteService;
        _markdownService = markdownService;
        Notes.CollectionChanged += OnNotesCollectionChanged;
    }

    [ObservableProperty]
    private NoteModel? _selectedNote;

    [ObservableProperty]
    private string _editContent = string.Empty;

    [ObservableProperty]
    private string _previewHtml = string.Empty;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isEditorVisible = true;

    [ObservableProperty]
    private bool _isPreviewVisible = true;

    [ObservableProperty]
    private FolderModel? _selectedFolder;

    [ObservableProperty]
    private string? _selectedTag;

    [ObservableProperty]
    private bool _isSearching;

    [ObservableProperty]
    private NoteSortMode _sortMode = NoteSortMode.UpdatedTime;

    [ObservableProperty]
    private int _wordCount;

    [ObservableProperty]
    private int _charCount;

    public event Action<string>? InsertMarkdownRequested;

    partial void OnSelectedNoteChanged(NoteModel? value)
    {
        _saveCts?.Cancel();
        if (value is null) { EditContent = string.Empty; PreviewHtml = string.Empty; UpdateCounts(string.Empty); return; }
        EditContent = value.Content;
        UpdateCounts(value.Content);
        UpdatePreview();
    }

    partial void OnSelectedFolderChanged(FolderModel? value)
    {
        if (!IsSearching)
            _ = LoadNotesForFolderAsync();
    }

    partial void OnSearchQueryChanged(string value)
    {
        IsSearching = !string.IsNullOrWhiteSpace(value);
        if (IsSearching)
            _ = SearchNotesAsync();
        else
            _ = LoadNotesForFolderAsync();
    }

    partial void OnEditContentChanged(string value)
    {
        if (SelectedNote is null) return;
        SelectedNote.Content = value;
        UpdateCounts(value);
        DebouncedUpdatePreview();
        DebouncedSave();
    }

    partial void OnSortModeChanged(NoteSortMode value)
    {
        _ = LoadNotesForFolderAsync();
    }

    private void UpdateCounts(string text)
    {
        CharCount = text.Length;
        WordCount = string.IsNullOrWhiteSpace(text) ? 0 : text.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;
    }

    private void DebouncedUpdatePreview()
    {
        _previewCts?.Cancel();
        _previewCts = new CancellationTokenSource();
        _ = DebouncedUpdatePreviewAsync(_previewCts.Token);
    }

    private async Task DebouncedUpdatePreviewAsync(CancellationToken ct)
    {
        try
        {
            await Task.Delay(150, ct);
            var imagesPath = _noteService.GetImagesPath();
            PreviewHtml = _markdownService.ToHtmlWithLocalImages(EditContent, imagesPath);
        }
        catch (OperationCanceledException) { }
    }

    private void UpdatePreview()
    {
        var imagesPath = _noteService.GetImagesPath();
        PreviewHtml = _markdownService.ToHtmlWithLocalImages(EditContent, imagesPath);
    }

    private void DebouncedSave()
    {
        _saveCts?.Cancel();
        _saveCts = new CancellationTokenSource();
        _ = DebouncedSaveAsync(_saveCts.Token);
    }

    private async Task DebouncedSaveAsync(CancellationToken ct)
    {
        try
        {
            await Task.Delay(500, ct);
            if (SelectedNote is not null && !ct.IsCancellationRequested)
            {
                await _noteService.SaveAsync(SelectedNote);
                RefreshAllTags();
            }
        }
        catch (OperationCanceledException) { }
    }

    private void RefreshAllTags()
    {
        AllTags.Clear();
        foreach (var tag in Notes.SelectMany(n => n.Tags).Distinct().OrderBy(t => t))
            AllTags.Add(tag);
    }

    private void RebuildTree()
    {
        TreeNodes.Clear();
        foreach (var folder in Folders)
        {
            var node = new TreeFolderNode { Folder = folder };
            var folderNotes = SortNotes(Notes.Where(n => n.FolderId == folder.Id)).ToList();
            foreach (var note in folderNotes)
                node.Notes.Add(note);
            TreeNodes.Add(node);
        }
    }

    private IEnumerable<NoteModel> SortNotes(IEnumerable<NoteModel> notes) => SortMode switch
    {
        NoteSortMode.CreatedTime => notes.OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.CreatedAt),
        NoteSortMode.Title => notes.OrderByDescending(n => n.IsPinned).ThenBy(n => n.Title, StringComparer.CurrentCultureIgnoreCase),
        _ => notes.OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.UpdatedAt)
    };

    [RelayCommand]
    private async Task LoadNotesAsync()
    {
        IsLoading = true;
        try
        {
            var folders = await _noteService.LoadFoldersAsync();
            Folders.Clear();
            foreach (var f in folders) Folders.Add(f);
            SelectedFolder = Folders.FirstOrDefault();

            var allNotes = new List<NoteModel>();
            foreach (var folder in Folders)
            {
                var notes = await _noteService.LoadNotesByFolderAsync(folder.Id, SortMode);
                allNotes.AddRange(notes);
            }

            Notes.Clear();
            foreach (var n in SortNotes(allNotes)) Notes.Add(n);
            RefreshAllTags();
            RebuildTree();

            if (Notes.Count > 0)
                SelectedNote = Notes[0];
            else
                await CreateNoteAsync();
        }
        finally { IsLoading = false; }
    }

    private async Task LoadNotesForFolderAsync()
    {
        var folderId = SelectedFolder?.Id;
        var notes = await _noteService.LoadNotesByFolderAsync(folderId ?? string.Empty, SortMode);
        Notes.Clear();
        foreach (var n in notes) Notes.Add(n);
        RefreshAllTags();
        RebuildTree();
        SelectedNote = Notes.FirstOrDefault();
    }

    [RelayCommand]
    private async Task CreateNoteAsync()
    {
        var folderId = SelectedFolder?.Id ?? string.Empty;
        var note = await _noteService.CreateAsync(folderId);
        Notes.Insert(0, note);
        RebuildTree();
        SelectedNote = note;
    }

    [RelayCommand]
    private async Task DeleteNoteAsync(NoteModel? note)
    {
        if (note is null) return;
        await _noteService.DeleteAsync(note);
        Notes.Remove(note);
        RefreshAllTags();
        RebuildTree();
        if (SelectedNote == note) SelectedNote = Notes.FirstOrDefault();
    }

    [RelayCommand]
    private async Task RenameNoteAsync(NoteModel? note)
    {
        if (note is null) return;
        await _noteService.RenameAsync(note, note.Title);
        RebuildTree();
    }

    [RelayCommand]
    private async Task ImportNoteAsync()
    {
        var picker = new Windows.Storage.Pickers.FileOpenPicker();
        picker.FileTypeFilter.Add(".md");
        picker.FileTypeFilter.Add(".txt");
        picker.FileTypeFilter.Add(".markdown");
        picker.SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.DocumentsLibrary;

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(((App)App.Current).MainWindowRef);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

        var file = await picker.PickSingleFileAsync();
        if (file is null) return;

        await ImportFileAsync(file.Path);
    }

    [RelayCommand]
    private async Task TogglePinAsync(NoteModel? note)
    {
        if (note is null) return;
        await _noteService.TogglePinAsync(note);
        RebuildTree();
    }

    [RelayCommand]
    private async Task CreateFolderAsync(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        var folder = await _noteService.CreateFolderAsync(name);
        Folders.Add(folder);
        RebuildTree();
    }

    [RelayCommand]
    private async Task DeleteFolderAsync(string? folderId)
    {
        if (string.IsNullOrEmpty(folderId)) return;
        await _noteService.DeleteFolderAsync(folderId);
        var folder = Folders.FirstOrDefault(f => f.Id == folderId);
        if (folder is not null && !folder.IsDefault) Folders.Remove(folder);
        RebuildTree();
    }

    [RelayCommand]
    private async Task RenameFolderAsync(string? param)
    {
        if (string.IsNullOrEmpty(param)) return;
        var parts = param.Split('|', 2);
        if (parts.Length < 2) return;
        var folderId = parts[0];
        var newName = parts[1];
        var folder = Folders.FirstOrDefault(f => f.Id == folderId);
        if (folder is not null)
        {
            folder.Name = newName;
            await _noteService.RenameFolderAsync(folderId, newName);
            RebuildTree();
        }
    }

    public async Task MoveNoteAsync(NoteModel note, string targetFolderId)
    {
        if (note.FolderId == targetFolderId) return;
        note.FolderId = targetFolderId;
        await _noteService.SaveAsync(note);
        RebuildTree();
    }

    private async Task SearchNotesAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchQuery)) return;
        var results = await _noteService.SearchNotesAsync(SearchQuery);
        Notes.Clear();
        foreach (var n in results) Notes.Add(n);
        RebuildTree();
        SelectedNote = Notes.FirstOrDefault();
    }

    [RelayCommand]
    private void DoSearch(string query)
    {
        SearchQuery = query;
        if (string.IsNullOrWhiteSpace(query))
        {
            IsSearching = false;
            _ = LoadNotesForFolderAsync();
        }
        else
        {
            IsSearching = true;
            _ = SearchNotesAsync();
        }
    }

    [RelayCommand]
    private void ToggleEditor()
    {
        if (IsEditorVisible && !IsPreviewVisible) return;
        IsEditorVisible = !IsEditorVisible;
    }

    [RelayCommand]
    private void TogglePreview()
    {
        if (IsPreviewVisible && !IsEditorVisible) return;
        IsPreviewVisible = !IsPreviewVisible;
    }

    [RelayCommand]
    private void SelectTag(string? tag)
    {
        SelectedTag = tag;
    }

    [RelayCommand]
    private void InsertMarkdown(string token)
    {
        InsertMarkdownRequested?.Invoke(token);
    }

    public async Task<string> CopyImageAsync(string sourcePath)
    {
        return await _noteService.CopyImageAsync(sourcePath);
    }

    public async Task ImportFileAsync(string filePath)
    {
        var folderId = SelectedFolder?.Id ?? string.Empty;
        var note = await _noteService.ImportAsync(filePath, folderId);
        Notes.Insert(0, note);
        RebuildTree();
        SelectedNote = note;
    }

    private void OnNotesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        DeleteNoteCommand.NotifyCanExecuteChanged();
    }
}
