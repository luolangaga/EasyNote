using EasyNote.Styles;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace EasyNote.Dialogs;

public sealed class DiagramDialog : ContentDialog
{
    private readonly string _diagramType;
    private TextBox _codeBox = null!;
    private WebView2 _preview = null!;
    private bool _webViewReady;

    public string? ResultMarkdown { get; private set; }

    private DiagramDialog(string diagramType)
    {
        _diagramType = diagramType;

        Title = diagramType == "Flowchart" ? "插入流程图" : "插入甘特图";
        PrimaryButtonText = "插入";
        CloseButtonText = "取消";
        DefaultButton = ContentDialogButton.Primary;
        CornerRadius = new CornerRadius(8);

        BuildContent();
    }

    public static async Task<string?> ShowAsync(XamlRoot xamlRoot, string diagramType)
    {
        var dialog = new DiagramDialog(diagramType) { XamlRoot = xamlRoot };
        var result = await dialog.ShowAsync();
        return result == ContentDialogResult.Primary ? dialog.ResultMarkdown : null;
    }

    private void BuildContent()
    {
        var grid = new Grid { RowSpacing = 12 };
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var editorPanel = new StackPanel { Spacing = 4 };
        editorPanel.Children.Add(new TextBlock
        {
            Text = "Mermaid 代码",
            Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"]
        });

        _codeBox = new TextBox
        {
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new Microsoft.UI.Xaml.Media.FontFamily("Cascadia Code, Consolas"),
            FontSize = 13,
            MinHeight = 140,
            MaxHeight = 260,
            PlaceholderText = "输入 Mermaid 代码...",
            Text = GetDefaultCode(_diagramType)
        };
        _codeBox.TextChanged += OnCodeChanged;
        editorPanel.Children.Add(_codeBox);
        Grid.SetRow(editorPanel, 0);
        grid.Children.Add(editorPanel);

        var previewPanel = new StackPanel { Spacing = 4 };
        previewPanel.Children.Add(new TextBlock
        {
            Text = "预览",
            Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"]
        });

        _preview = new WebView2
        {
            MinHeight = 140,
            MaxHeight = 260,
            DefaultBackgroundColor = Microsoft.UI.Colors.Transparent
        };
        previewPanel.Children.Add(_preview);
        Grid.SetRow(previewPanel, 1);
        grid.Children.Add(previewPanel);

        Content = grid;

        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await _preview.EnsureCoreWebView2Async();
        _webViewReady = true;

        var libsPath = MarkdownHtmlStyle.GetLibsPath();
        if (Directory.Exists(libsPath))
        {
            _preview.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "easynote.local", libsPath, Microsoft.Web.WebView2.Core.CoreWebView2HostResourceAccessKind.Allow);
        }

        UpdatePreview();
    }

    private void OnCodeChanged(object sender, TextChangedEventArgs e)
    {
        if (_webViewReady)
            UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (_preview.CoreWebView2 is null) return;

        var code = _codeBox.Text.Trim();
        if (string.IsNullOrEmpty(code))
        {
            _preview.CoreWebView2.NavigateToString("<html><body style='display:flex;align-items:center;justify-content:center;height:100vh;color:#999;font-family:Segoe UI;'>在上方输入代码查看预览</body></html>");
            return;
        }

        var html = MarkdownHtmlStyle.WrapHtml($"<pre class=\"mermaid\">\n{System.Net.WebUtility.HtmlEncode(code)}\n</pre>");
        _preview.CoreWebView2.NavigateToString(html);

        ResultMarkdown = $"\n```mermaid\n{code}\n```\n";
    }

    private static string GetDefaultCode(string diagramType) => diagramType switch
    {
        "Flowchart" => """
            graph TD
                A[开始] --> B{判断条件}
                B -->|是| C[执行操作A]
                B -->|否| D[执行操作B]
                C --> E[结束]
                D --> E
            """,
        "Gantt" => """
            gantt
                title 项目进度
                dateFormat  YYYY-MM-DD
                section 规划
                需求分析       :a1, 2026-01-01, 10d
                方案设计       :after a1, 5d
                section 开发
                编码实现       :2026-01-16, 15d
                单元测试       :2026-01-20, 10d
                section 上线
                集成测试       :2026-02-01, 5d
                部署发布       :2026-02-06, 3d
            """,
        _ => ""
    };
}
