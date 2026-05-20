using EasyNote.Models;

namespace EasyNote.Services;

public enum NoteSortMode
{
    UpdatedTime,
    CreatedTime,
    Title
}

public interface INoteService
{
    Task<IReadOnlyList<FolderModel>> LoadFoldersAsync();
    Task<IReadOnlyList<NoteModel>> LoadNotesByFolderAsync(string folderId, NoteSortMode sort = NoteSortMode.UpdatedTime);
    Task<IReadOnlyList<NoteModel>> SearchNotesAsync(string query);
    Task<NoteModel> CreateAsync(string folderId);
    Task SaveAsync(NoteModel note);
    Task RenameAsync(NoteModel note, string newTitle);
    Task DeleteAsync(NoteModel note);
    Task<NoteModel> ImportAsync(string filePath, string folderId);
    Task<IReadOnlyList<NoteModel>> LoadTrashAsync();
    Task RestoreFromTrashAsync(Guid noteId);
    Task PermanentDeleteAsync(Guid noteId);
    Task EmptyTrashAsync();
    Task TogglePinAsync(NoteModel note);
    Task<FolderModel> CreateFolderAsync(string name);
    Task DeleteFolderAsync(string folderId);
    Task RenameFolderAsync(string folderId, string newName);
    Task<string> CopyImageAsync(string sourcePath);
    string GetStoragePath();
    string GetImagesPath();
}
