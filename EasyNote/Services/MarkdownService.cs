using Markdig;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace EasyNote.Services;

public sealed class MarkdownService : IMarkdownService
{
    private readonly MarkdownPipeline _pipeline;
    private readonly string _imagesPath;

    public MarkdownService(INoteService noteService)
    {
        _imagesPath = noteService.GetImagesPath();
        _pipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .UseEmojiAndSmiley()
            .UseYamlFrontMatter()
            .UseMathematics()
            .UseDiagrams()
            .UsePreciseSourceLocation()
            .Build();
    }

    public string ToHtml(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
            return string.Empty;
        var document = Markdown.Parse(markdown, _pipeline);
        AddLineAttributes(document);
        return document.ToHtml(_pipeline);
    }

    public string ToHtmlWithLocalImages(string markdown, string imagesPath)
    {
        if (string.IsNullOrWhiteSpace(markdown))
            return string.Empty;

        var document = Markdown.Parse(markdown, _pipeline);
        AddLineAttributes(document);
        var html = document.ToHtml(_pipeline);
        return ReplaceLocalImageRefs(html, imagesPath);
    }

    private static void AddLineAttributes(MarkdownObject root)
    {
        if (root is LeafBlock leaf && leaf.Span.Start >= 0 && leaf.Line >= 0)
        {
            var attrs = leaf.GetAttributes();
            attrs.AddPropertyIfNotExist("data-line", (leaf.Line + 1).ToString());
        }
        if (root is ContainerBlock container)
        {
            foreach (var child in container)
                AddLineAttributes(child);
        }
    }

    private static string ReplaceLocalImageRefs(string html, string imagesPath)
    {
        if (!Directory.Exists(imagesPath)) return html;

        var result = html;
        foreach (var file in Directory.GetFiles(imagesPath))
        {
            var fileName = Path.GetFileName(file);
            var marker = $"local-image:{fileName}";
            if (!result.Contains(marker)) continue;

            try
            {
                var bytes = File.ReadAllBytes(file);
                var ext = Path.GetExtension(file).TrimStart('.').ToLowerInvariant();
                var mime = ext switch
                {
                    "jpg" or "jpeg" => "image/jpeg",
                    "png" => "image/png",
                    "gif" => "image/gif",
                    "bmp" => "image/bmp",
                    "webp" => "image/webp",
                    _ => "image/png"
                };
                var base64 = Convert.ToBase64String(bytes);
                var dataUri = $"data:{mime};base64,{base64}";
                result = result.Replace(marker, dataUri);
            }
            catch { }
        }

        return result;
    }
}