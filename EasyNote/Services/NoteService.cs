using EasyNote.Models;
using System.Text.Json;

namespace EasyNote.Services;

public sealed class NoteService : INoteService
{
    private readonly string _storagePath;
    private readonly string _imagesPath;
    private readonly string _metadataPath;
    private readonly string _metadataBackupPath;
    private readonly string _notesPath;
    private readonly string _trashPath;
    private AppMetadata? _metadata;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public NoteService()
    {
        try
        {
            _storagePath = Windows.Storage.ApplicationData.Current.LocalFolder.Path;
        }
        catch
        {
            _storagePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "EasyNote");
        }
        _imagesPath = Path.Combine(_storagePath, "images");
        _metadataPath = Path.Combine(_storagePath, "metadata.json");
        _metadataBackupPath = Path.Combine(_storagePath, "metadata.json.bak");
        _notesPath = Path.Combine(_storagePath, "notes");
        _trashPath = Path.Combine(_storagePath, "trash");
        Directory.CreateDirectory(_storagePath);
        Directory.CreateDirectory(_imagesPath);
        Directory.CreateDirectory(_notesPath);
        Directory.CreateDirectory(_trashPath);
    }

    private async Task<AppMetadata> GetMetadataAsync()
    {
        if (_metadata is not null) return _metadata;

        if (File.Exists(_metadataPath))
        {
            var json = await File.ReadAllTextAsync(_metadataPath);
            _metadata = JsonSerializer.Deserialize<AppMetadata>(json, JsonOptions) ?? new AppMetadata();
        }
        else
        {
            _metadata = new AppMetadata();
            var defaultFolder = new FolderModel { Name = "默认分组", IsDefault = true, Order = 0 };
            _metadata.Folders.Add(defaultFolder);
            await SaveMetadataAsync();
        }

        return _metadata;
    }

    private async Task SaveMetadataAsync()
    {
        if (_metadata is null) return;
        if (File.Exists(_metadataPath))
        {
            try { File.Copy(_metadataPath, _metadataBackupPath, true); } catch { }
        }
        var json = JsonSerializer.Serialize(_metadata, JsonOptions);
        await File.WriteAllTextAsync(_metadataPath, json);
    }

    private NoteModel ToNoteModel(NoteMetadata nm, string content) => new()
    {
        Id = nm.Id,
        Title = nm.Title,
        Content = content,
        FolderId = nm.FolderId,
        Tags = nm.Tags ?? [],
        IsPinned = nm.IsPinned,
        CreatedAt = nm.CreatedAt,
        UpdatedAt = nm.UpdatedAt
    };

    private NoteMetadata ToNoteMetadata(NoteModel note) => new()
    {
        Id = note.Id,
        Title = note.Title,
        FolderId = note.FolderId,
        Tags = note.Tags ?? [],
        IsPinned = note.IsPinned,
        CreatedAt = note.CreatedAt,
        UpdatedAt = note.UpdatedAt
    };

    public async Task<IReadOnlyList<FolderModel>> LoadFoldersAsync()
    {
        var meta = await GetMetadataAsync();
        return meta.Folders.OrderBy(f => f.Order).ToList();
    }

    public async Task<IReadOnlyList<NoteModel>> LoadNotesByFolderAsync(string folderId, NoteSortMode sort = NoteSortMode.UpdatedTime)
    {
        var meta = await GetMetadataAsync();

        var noteMetas = string.IsNullOrEmpty(folderId)
            ? meta.Notes
            : meta.Notes.Where(n => n.FolderId == folderId).ToList();

        var notes = new List<NoteModel>();
        foreach (var nm in noteMetas)
        {
            var filePath = Path.Combine(_notesPath, $"{nm.Id:N}.md");
            if (!File.Exists(filePath)) continue;
            var content = await File.ReadAllTextAsync(filePath);
            notes.Add(ToNoteModel(nm, content));
        }

        return sort switch
        {
            NoteSortMode.CreatedTime => notes.OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.CreatedAt).ToList(),
            NoteSortMode.Title => notes.OrderByDescending(n => n.IsPinned).ThenBy(n => n.Title, StringComparer.CurrentCultureIgnoreCase).ToList(),
            _ => notes.OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.UpdatedAt).ToList()
        };
    }

    public async Task<IReadOnlyList<NoteModel>> SearchNotesAsync(string query)
    {
        var meta = await GetMetadataAsync();
        var lowerQuery = query.TrimStart('#').ToLowerInvariant();
        var notes = new List<NoteModel>();

        foreach (var nm in meta.Notes)
        {
            var filePath = Path.Combine(_notesPath, $"{nm.Id:N}.md");
            if (!File.Exists(filePath)) continue;
            var content = await File.ReadAllTextAsync(filePath);

            if (nm.Title.ToLowerInvariant().Contains(lowerQuery) ||
                content.ToLowerInvariant().Contains(lowerQuery) ||
                (nm.Tags ?? []).Any(t => t.ToLowerInvariant().Contains(lowerQuery)))
            {
                notes.Add(ToNoteModel(nm, content));
            }
        }

        return notes.OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.UpdatedAt).ToList();
    }

    public async Task<NoteModel> CreateAsync(string folderId)
    {
        var meta = await GetMetadataAsync();
        var folder = string.IsNullOrEmpty(folderId)
            ? meta.Folders.FirstOrDefault(f => f.IsDefault)?.Id ?? meta.Folders[0].Id
            : folderId;

        var note = new NoteModel
        {
            Title = "新建便签",
            Content = string.Empty,
            FolderId = folder
        };

        await SaveAsync(note);
        return note;
    }

    public async Task SaveAsync(NoteModel note)
    {
        var meta = await GetMetadataAsync();
        note.UpdatedAt = DateTime.UtcNow;
        if (string.IsNullOrWhiteSpace(note.Title))
            note.Title = "新建便签";

        var filePath = Path.Combine(_notesPath, note.FileName);
        await File.WriteAllTextAsync(filePath, note.Content);

        var existingIdx = meta.Notes.FindIndex(n => n.Id == note.Id);
        var noteMeta = ToNoteMetadata(note);

        if (existingIdx >= 0)
            meta.Notes[existingIdx] = noteMeta;
        else
            meta.Notes.Add(noteMeta);

        await SaveMetadataAsync();
    }

    public async Task RenameAsync(NoteModel note, string newTitle)
    {
        note.Title = newTitle;
        note.UpdatedAt = DateTime.UtcNow;
        await SaveAsync(note);
    }

    public async Task DeleteAsync(NoteModel note)
    {
        var meta = await GetMetadataAsync();
        var noteMeta = meta.Notes.FirstOrDefault(n => n.Id == note.Id);
        if (noteMeta is null) return;

        noteMeta.DeletedAt = DateTime.UtcNow;
        meta.Notes.Remove(noteMeta);
        meta.Trash.Add(noteMeta);

        var srcFile = Path.Combine(_notesPath, note.FileName);
        if (File.Exists(srcFile))
        {
            var dstFile = Path.Combine(_trashPath, note.FileName);
            try { File.Move(srcFile, dstFile, true); } catch { }
        }

        await SaveMetadataAsync();
    }

    public async Task<NoteModel> ImportAsync(string filePath, string folderId)
    {
        if (!File.Exists(filePath)) throw new FileNotFoundException(filePath);
        var content = await File.ReadAllTextAsync(filePath);
        var title = Path.GetFileNameWithoutExtension(filePath);
        if (string.IsNullOrWhiteSpace(title)) title = "导入便签";

        var note = new NoteModel
        {
            Title = title,
            Content = content,
            FolderId = folderId
        };

        await SaveAsync(note);
        return note;
    }

    public async Task<IReadOnlyList<NoteModel>> LoadTrashAsync()
    {
        var meta = await GetMetadataAsync();
        var notes = new List<NoteModel>();
        foreach (var nm in meta.Trash)
        {
            var filePath = Path.Combine(_trashPath, $"{nm.Id:N}.md");
            if (!File.Exists(filePath)) continue;
            var content = await File.ReadAllTextAsync(filePath);
            notes.Add(ToNoteModel(nm, content));
        }
        return notes.OrderByDescending(n => n.UpdatedAt).ToList();
    }

    public async Task RestoreFromTrashAsync(Guid noteId)
    {
        var meta = await GetMetadataAsync();
        var noteMeta = meta.Trash.FirstOrDefault(n => n.Id == noteId);
        if (noteMeta is null) return;

        noteMeta.DeletedAt = null;
        meta.Trash.Remove(noteMeta);
        if (!meta.Folders.Any(f => f.Id == noteMeta.FolderId))
            noteMeta.FolderId = meta.Folders.FirstOrDefault(f => f.IsDefault)?.Id ?? meta.Folders[0].Id;
        meta.Notes.Add(noteMeta);

        var srcFile = Path.Combine(_trashPath, $"{noteId:N}.md");
        if (File.Exists(srcFile))
        {
            var dstFile = Path.Combine(_notesPath, $"{noteId:N}.md");
            try { File.Move(srcFile, dstFile, true); } catch { }
        }

        await SaveMetadataAsync();
    }

    public async Task PermanentDeleteAsync(Guid noteId)
    {
        var meta = await GetMetadataAsync();
        meta.Trash.RemoveAll(n => n.Id == noteId);
        var filePath = Path.Combine(_trashPath, $"{noteId:N}.md");
        if (File.Exists(filePath)) File.Delete(filePath);
        await SaveMetadataAsync();
    }

    public async Task EmptyTrashAsync()
    {
        var meta = await GetMetadataAsync();
        foreach (var nm in meta.Trash)
        {
            var filePath = Path.Combine(_trashPath, $"{nm.Id:N}.md");
            if (File.Exists(filePath)) File.Delete(filePath);
        }
        meta.Trash.Clear();
        await SaveMetadataAsync();
    }

    public async Task TogglePinAsync(NoteModel note)
    {
        note.IsPinned = !note.IsPinned;
        await SaveAsync(note);
    }

    public async Task<FolderModel> CreateFolderAsync(string name)
    {
        var meta = await GetMetadataAsync();
        var folder = new FolderModel
        {
            Name = name,
            Order = meta.Folders.Count,
            IsDefault = meta.Folders.Count == 0
        };
        meta.Folders.Add(folder);
        await SaveMetadataAsync();
        return folder;
    }

    public async Task DeleteFolderAsync(string folderId)
    {
        var meta = await GetMetadataAsync();
        var folder = meta.Folders.FirstOrDefault(f => f.Id == folderId);
        if (folder is null || folder.IsDefault) return;

        var defaultFolder = meta.Folders.FirstOrDefault(f => f.IsDefault) ?? meta.Folders[0];
        foreach (var note in meta.Notes.Where(n => n.FolderId == folderId).ToList())
            note.FolderId = defaultFolder.Id;

        meta.Folders.Remove(folder);
        await SaveMetadataAsync();
    }

    public async Task RenameFolderAsync(string folderId, string newName)
    {
        var meta = await GetMetadataAsync();
        var folder = meta.Folders.FirstOrDefault(f => f.Id == folderId);
        if (folder is not null)
        {
            folder.Name = newName;
            await SaveMetadataAsync();
        }
    }

    public async Task<string> CopyImageAsync(string sourcePath)
    {
        if (!File.Exists(sourcePath)) return string.Empty;
        var ext = Path.GetExtension(sourcePath);
        var fileName = $"{Guid.NewGuid():N}{ext}";
        var destPath = Path.Combine(_imagesPath, fileName);
        await Task.Run(() => File.Copy(sourcePath, destPath, true));
        return $"local-image:{fileName}";
    }

    public string GetStoragePath() => _storagePath;
    public string GetImagesPath() => _imagesPath;
}
