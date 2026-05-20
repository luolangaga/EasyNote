using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace EasyNotePowerToyExtension;

[UnconditionalSuppressMessage("AotAnalysis", "IL3050:RequiresDynamicCode", Justification = "JsonSerializer is used with known types")]
[UnconditionalSuppressMessage("TrimAnalysis", "IL2026:RequiresUnreferencedCode", Justification = "JsonSerializer is used with known types")]
internal sealed class NoteStorageService
{
    private readonly string _storagePath;
    private readonly string _metadataPath;
    private readonly string _notesPath;
    private AppMetadata? _metadata;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public NoteStorageService()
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

        _metadataPath = Path.Combine(_storagePath, "metadata.json");
        _notesPath = Path.Combine(_storagePath, "notes");
    }

    public string StoragePath => _storagePath;

    public AppMetadata GetMetadata()
    {
        if (_metadata is not null) return _metadata;

        if (File.Exists(_metadataPath))
        {
            var json = File.ReadAllText(_metadataPath);
            _metadata = JsonSerializer.Deserialize<AppMetadata>(json, JsonOptions) ?? new AppMetadata();
        }
        else
        {
            _metadata = new AppMetadata();
            var defaultFolder = new FolderInfo { Name = "默认分组", IsDefault = true, Order = 0 };
            _metadata.Folders.Add(defaultFolder);
            SaveMetadata();
        }

        return _metadata;
    }

    private void SaveMetadata()
    {
        if (_metadata is null) return;
        var json = JsonSerializer.Serialize(_metadata, JsonOptions);
        Directory.CreateDirectory(_storagePath);
        File.WriteAllText(_metadataPath, json);
    }

    public IReadOnlyList<FolderInfo> LoadFolders()
    {
        var meta = GetMetadata();
        return meta.Folders.OrderBy(f => f.Order).ToList();
    }

    public IReadOnlyList<NoteInfo> LoadNotesByFolder(string folderId)
    {
        var meta = GetMetadata();
        var noteMetas = string.IsNullOrEmpty(folderId)
            ? meta.Notes
            : meta.Notes.Where(n => n.FolderId == folderId).ToList();

        var notes = new List<NoteInfo>();
        foreach (var nm in noteMetas)
        {
            var filePath = Path.Combine(_notesPath, $"{nm.Id:N}.md");
            if (!File.Exists(filePath)) continue;

            var content = File.ReadAllText(filePath);
            notes.Add(new NoteInfo
            {
                Id = nm.Id,
                Title = nm.Title,
                Content = content,
                FolderId = nm.FolderId,
                Tags = nm.Tags ?? [],
                CreatedAt = nm.CreatedAt,
                UpdatedAt = nm.UpdatedAt
            });
        }

        return notes.OrderByDescending(n => n.UpdatedAt).ToList();
    }

    public IReadOnlyList<NoteInfo> SearchNotes(string query)
    {
        var meta = GetMetadata();
        var lowerQuery = query.TrimStart('#').ToLowerInvariant();
        var notes = new List<NoteInfo>();

        foreach (var nm in meta.Notes)
        {
            var filePath = Path.Combine(_notesPath, $"{nm.Id:N}.md");
            if (!File.Exists(filePath)) continue;

            var content = File.ReadAllText(filePath);

            if (nm.Title.Contains(lowerQuery, StringComparison.OrdinalIgnoreCase) ||
                content.Contains(lowerQuery, StringComparison.OrdinalIgnoreCase) ||
                (nm.Tags ?? []).Any(t => t.Contains(lowerQuery, StringComparison.OrdinalIgnoreCase)))
            {
                notes.Add(new NoteInfo
                {
                    Id = nm.Id,
                    Title = nm.Title,
                    Content = content,
                    FolderId = nm.FolderId,
                    Tags = nm.Tags ?? [],
                    CreatedAt = nm.CreatedAt,
                    UpdatedAt = nm.UpdatedAt
                });
            }
        }

        return notes.OrderByDescending(n => n.UpdatedAt).ToList();
    }

    public NoteInfo CreateNote(string title, string content, string folderId)
    {
        var meta = GetMetadata();
        var folder = string.IsNullOrEmpty(folderId)
            ? meta.Folders.FirstOrDefault(f => f.IsDefault)?.Id ?? (meta.Folders.Count > 0 ? meta.Folders[0].Id : string.Empty)
            : folderId;

        var note = new NoteInfo
        {
            Title = string.IsNullOrWhiteSpace(title) ? "新建便签" : title,
            Content = content,
            FolderId = folder
        };

        SaveNote(note);
        return note;
    }

    public void SaveNote(NoteInfo note)
    {
        var meta = GetMetadata();
        note.UpdatedAt = DateTime.UtcNow;
        if (string.IsNullOrWhiteSpace(note.Title))
            note.Title = "新建便签";

        Directory.CreateDirectory(_notesPath);
        var filePath = Path.Combine(_notesPath, note.FileName);
        File.WriteAllText(filePath, note.Content);

        var existingIdx = meta.Notes.FindIndex(n => n.Id == note.Id);
        var noteMeta = new NoteMetadataEntry
        {
            Id = note.Id,
            Title = note.Title,
            FolderId = note.FolderId,
            Tags = note.Tags ?? [],
            CreatedAt = note.CreatedAt,
            UpdatedAt = note.UpdatedAt
        };

        if (existingIdx >= 0)
            meta.Notes[existingIdx] = noteMeta;
        else
            meta.Notes.Add(noteMeta);

        SaveMetadata();
    }

    public void DeleteNote(Guid noteId)
    {
        var meta = GetMetadata();
        var filePath = Path.Combine(_notesPath, $"{noteId:N}.md");
        if (File.Exists(filePath))
            File.Delete(filePath);

        meta.Notes.RemoveAll(n => n.Id == noteId);
        SaveMetadata();
    }
}

internal sealed class AppMetadata
{
    public List<FolderInfo> Folders { get; set; } = [];
    public List<NoteMetadataEntry> Notes { get; set; } = [];
}

internal sealed class FolderInfo
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public int Order { get; set; }
    public bool IsDefault { get; set; }
}

internal sealed class NoteMetadataEntry
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string FolderId { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

internal sealed class NoteInfo
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string FolderId { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string FileName => $"{Id:N}.md";
}
