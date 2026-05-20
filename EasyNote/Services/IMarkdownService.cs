namespace EasyNote.Services;

public interface IMarkdownService
{
    string ToHtml(string markdown);
    string ToHtmlWithLocalImages(string markdown, string imagesPath);
}