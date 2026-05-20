using EasyNote.Models;
using EasyNote.Styles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Web.WebView2.Core;

namespace EasyNote.Services;

public interface IExportService
{
    Task ExportAsHtmlAsync(NoteModel note, IMarkdownService mdService, MdStyle mdStyle);
    Task ExportAsMarkdownAsync(NoteModel note);
    Task ExportAsPdfAsync(NoteModel note);
}

public sealed class ExportService : IExportService
{
    public async Task ExportAsHtmlAsync(NoteModel note, IMarkdownService mdService, MdStyle mdStyle)
    {
        var path = await PickSaveFileAsync(".html", "HTML 文件", note.Title);
        if (path is null) return;

        var imagesPath = GetImagesPath();
        var html = mdService.ToHtmlWithLocalImages(note.Content, imagesPath);
        var fullHtml = MarkdownHtmlStyle.WrapHtml(html, mdStyle);

        await File.WriteAllTextAsync(path, fullHtml);
    }

    public async Task ExportAsMarkdownAsync(NoteModel note)
    {
        var path = await PickSaveFileAsync(".md", "Markdown 文件", note.Title);
        if (path is null) return;

        var content = note.Content;
        if (!content.StartsWith("# "))
            content = $"# {note.Title}\n\n{content}";

        await File.WriteAllTextAsync(path, content);
    }

    public async Task ExportAsPdfAsync(NoteModel note)
    {
        var path = await PickSaveFileAsync(".pdf", "PDF 文件", note.Title);
        if (path is null) return;

        var mdService = App.Services.GetRequiredService<IMarkdownService>();
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        var mdStyle = settingsService.Settings.MdStyle;

        var imagesPath = GetImagesPath();
        var html = mdService.ToHtmlWithLocalImages(note.Content, imagesPath);
        var fullHtml = MarkdownHtmlStyle.WrapHtml(html, mdStyle);

        var webView = new Microsoft.UI.Xaml.Controls.WebView2();
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(((App)App.Current).MainWindowRef);
        WinRT.Interop.InitializeWithWindow.Initialize(webView, hwnd);

        await webView.EnsureCoreWebView2Async();

        var libsPath = MarkdownHtmlStyle.GetLibsPath();
        if (Directory.Exists(libsPath))
        {
            webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "easynote.local", libsPath, CoreWebView2HostResourceAccessKind.Allow);
        }

        webView.CoreWebView2.NavigateToString(fullHtml);

        var tcs = new TaskCompletionSource<bool>();
        webView.CoreWebView2.NavigationCompleted += (s, e) =>
        {
            if (e.IsSuccess)
                tcs.TrySetResult(true);
            else
                tcs.TrySetException(new Exception($"Navigation failed: {e.WebErrorStatus}"));
        };

        await tcs.Task;

        var printSettings = webView.CoreWebView2.Environment.CreatePrintSettings();
        printSettings.ShouldPrintBackgrounds = true;
        printSettings.ShouldPrintHeaderAndFooter = false;
        printSettings.Orientation = CoreWebView2PrintOrientation.Portrait;

        await webView.CoreWebView2.PrintToPdfAsync(path, printSettings);
    }

    private static async Task<string?> PickSaveFileAsync(string extension, string filterName, string title)
    {
        var picker = new Windows.Storage.Pickers.FileSavePicker();
        picker.SuggestedFileName = SanitizeFileName(title);
        picker.FileTypeChoices.Add(filterName, [extension]);

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(((App)App.Current).MainWindowRef);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

        var file = await picker.PickSaveFileAsync();
        return file?.Path;
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var result = name.Trim();
        foreach (var c in invalid)
            result = result.Replace(c, '_');
        return string.IsNullOrEmpty(result) ? "export" : result;
    }

    private static string GetImagesPath()
    {
        try
        {
            var noteService = App.Services.GetRequiredService<INoteService>();
            return noteService.GetImagesPath();
        }
        catch
        {
            return string.Empty;
        }
    }
}