using EasyNote.Services;

namespace EasyNote.Styles;

public static class MarkdownHtmlStyle
{
    private const string BaseCss = """
        * { margin: 0; padding: 0; box-sizing: border-box; }
        body {
            font-family: var(--font-family);
            font-size: var(--font-size);
            line-height: var(--line-height);
            color: var(--text-primary);
            background: var(--bg-primary);
            padding: 20px 24px;
            overflow-wrap: break-word;
        }
        h1, h2, h3, h4, h5, h6 {
            margin-top: 24px; margin-bottom: 8px;
            font-weight: 600; line-height: 1.3;
        }
        h1 { font-size: 28px; }
        h2 { font-size: 22px; padding-bottom: 6px; border-bottom: 1px solid var(--border); }
        h3 { font-size: 18px; }
        h4 { font-size: 16px; }
        h5 { font-size: 14px; }
        h6 { font-size: 13px; color: var(--text-secondary); }
        p { margin-bottom: 12px; }
        a { color: var(--accent); text-decoration: none; }
        a:hover { text-decoration: underline; }
        strong { font-weight: 600; }
        em { font-style: italic; }
        code {
            font-family: 'Cascadia Code', 'Consolas', monospace;
            font-size: 13px; background: var(--code-bg);
            padding: 2px 6px; border-radius: 4px;
        }
        pre {
            background: var(--code-block-bg); color: var(--code-block-text);
            padding: 16px; border-radius: 8px; overflow-x: auto;
            margin-bottom: 12px; font-size: 13px; line-height: 1.5;
        }
        pre code { background: none; padding: 0; font-size: inherit; }
        blockquote {
            border-left: 3px solid var(--quote-border);
            margin: 12px 0; padding: 8px 16px;
            color: var(--text-secondary); background: var(--bg-secondary);
            border-radius: 0 6px 6px 0;
        }
        ul, ol { margin: 8px 0 12px 24px; }
        li { margin-bottom: 4px; }
        hr { border: none; border-top: 1px solid var(--border); margin: 20px 0; }
        table { width: 100%; border-collapse: collapse; margin: 12px 0; font-size: 14px; }
        th, td { padding: 8px 12px; border: 1px solid var(--border); text-align: left; }
        th { background: var(--table-header-bg); font-weight: 600; }
        img { max-width: 100%; border-radius: 6px; }
        input[type="checkbox"] { margin-right: 6px; accent-color: var(--accent); }
        .math-display { margin: 12px 0; overflow-x: auto; }
        .math-inline { display: inline; }
        .mermaid { margin: 12px 0; text-align: center; }
        """;

    private const string GitHubLight = """
        :root {
            --font-family: 'Segoe UI Variable', 'Segoe UI', system-ui, sans-serif;
            --font-size: 14px; --line-height: 1.6;
            --bg-primary: #ffffff; --bg-secondary: #f6f8fa;
            --text-primary: #1f2328; --text-secondary: #656d76;
            --accent: #0969da; --border: #d1d9e0;
            --code-bg: #eff1f3; --code-block-bg: #1b1f23; --code-block-text: #b5bfc7;
            --quote-border: #0969da; --table-header-bg: #f6f8fa;
        }
        """;

    private const string GitHubDark = """
        @media (prefers-color-scheme: dark) {
            :root {
                --bg-primary: #0d1117; --bg-secondary: #161b22;
                --text-primary: #e6edf3; --text-secondary: #8b949e;
                --accent: #58a6ff; --border: #30363d;
                --code-bg: #161b22; --code-block-bg: #0d1117; --code-block-text: #c9d1d9;
                --quote-border: #58a6ff; --table-header-bg: #161b22;
            }
        }
        """;

    private const string FreshLight = """
        :root {
            --font-family: 'Segoe UI Variable', 'Segoe UI', system-ui, sans-serif;
            --font-size: 15px; --line-height: 1.8;
            --bg-primary: #fafdf7; --bg-secondary: #f0f7ec;
            --text-primary: #2d4a3e; --text-secondary: #6b8f7b;
            --accent: #3a9d6a; --border: #c8dcc8;
            --code-bg: #eef5ea; --code-block-bg: #2d4a3e; --code-block-text: #b8d4b0;
            --quote-border: #3a9d6a; --table-header-bg: #eef5ea;
        }
        """;

    private const string FreshDark = """
        @media (prefers-color-scheme: dark) {
            :root {
                --bg-primary: #1a2e1a; --bg-secondary: #243624;
                --text-primary: #d4e8c8; --text-secondary: #8bb87a;
                --accent: #6dd5a0; --border: #3a5a3a;
                --code-bg: #243624; --code-block-bg: #0f1f0f; --code-block-text: #a8d4a0;
                --quote-border: #6dd5a0; --table-header-bg: #243624;
            }
        }
        """;

    private const string ClassicLight = """
        :root {
            --font-family: Georgia, 'Times New Roman', serif;
            --font-size: 16px; --line-height: 1.7;
            --bg-primary: #fffff5; --bg-secondary: #f5f5e8;
            --text-primary: #333333; --text-secondary: #666666;
            --accent: #8b4513; --border: #ccccaa;
            --code-bg: #f5f5e8; --code-block-bg: #2c2c2c; --code-block-text: #d4d4b8;
            --quote-border: #8b4513; --table-header-bg: #f5f5e8;
        }
        """;

    private const string ClassicDark = """
        @media (prefers-color-scheme: dark) {
            :root {
                --bg-primary: #1c1c14; --bg-secondary: #2a2a1e;
                --text-primary: #e8e8d0; --text-secondary: #a0a088;
                --accent: #d4a06a; --border: #4a4a36;
                --code-bg: #2a2a1e; --code-block-bg: #141410; --code-block-text: #c8c8a8;
                --quote-border: #d4a06a; --table-header-bg: #2a2a1e;
            }
        }
        """;

    public static string GetCss(MdStyle style)
    {
        return style switch
        {
            MdStyle.Fresh => FreshLight + FreshDark + BaseCss,
            MdStyle.Classic => ClassicLight + ClassicDark + BaseCss,
            _ => GitHubLight + GitHubDark + BaseCss
        };
    }

    private const string ScriptBlock = """
        <script>
            function initExtensions() {
                if (typeof mermaid !== 'undefined') {
                    mermaid.initialize({ startOnLoad: true, theme: 'default' });
                    mermaid.run();
                }
                if (typeof renderMathInElement !== 'undefined') {
                    renderMathInElement(document.body, {
                        delimiters: [
                            {left: '$$', right: '$$', display: true},
                            {left: '$', right: '$', display: false},
                            {left: '\\(', right: '\\)', display: false},
                            {left: '\\[', right: '\\]', display: true}
                        ],
                        throwOnError: false
                    });
                }
                document.querySelectorAll('a[href^="#"]').forEach(function(a) {
                    a.addEventListener('click', function(e) {
                        e.preventDefault();
                        var href = a.getAttribute('href');
                        var target = document.getElementById(href.substring(1));
                        if (target) target.scrollIntoView({ behavior: 'smooth' });
                    });
                });
            }
            initExtensions();
        </script>
        """;

    public static string WrapHtml(string bodyHtml, MdStyle style = MdStyle.GitHub, string? backgroundImage = null)
    {
        var css = GetCss(style);
        var bgStyle = string.IsNullOrEmpty(backgroundImage) ? "" : $"body {{ background-image: url('{backgroundImage}'); background-size: cover; background-position: center; background-attachment: fixed; }}";
        return $"""
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1.0">
                <link rel="stylesheet" href="https://easynote.local/katex/katex.min.css">
                <style>{css}</style>
                <style>{bgStyle}</style>
            </head>
            <body>{bodyHtml}
                <script src="https://easynote.local/katex/katex.min.js"></script>
                <script src="https://easynote.local/katex/auto-render.min.js"></script>
                <script src="https://easynote.local/mermaid/mermaid.min.js"></script>
            {ScriptBlock}
            </body>
            </html>
            """;
    }

    public static string GetLibsPath()
    {
        try
        {
            return Path.Combine(Windows.ApplicationModel.Package.Current.InstalledLocation.Path, "Assets", "libs");
        }
        catch
        {
            var exeDir = AppContext.BaseDirectory;
            return Path.Combine(exeDir, "Assets", "libs");
        }
    }
}
