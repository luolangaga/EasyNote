using EasyNote.Models;
using EasyNote.Services;
using EasyNote.Styles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyNote.Dialogs;

public sealed class ExportDialog : ContentDialog
{
    private readonly NoteModel _note;
    private readonly MdStyle _mdStyle;

    private ComboBox _formatCombo = null!;

    public bool ExportCompleted { get; private set; }

    private ExportDialog(NoteModel note, MdStyle mdStyle)
    {
        _note = note;
        _mdStyle = mdStyle;

        Title = "导出便签";
        PrimaryButtonText = "导出";
        CloseButtonText = "取消";
        DefaultButton = ContentDialogButton.Primary;
        CornerRadius = new CornerRadius(8);

        BuildContent();
    }

    public static async Task<bool> ShowAndExportAsync(XamlRoot xamlRoot, NoteModel note, MdStyle mdStyle)
    {
        var dialog = new ExportDialog(note, mdStyle) { XamlRoot = xamlRoot };
        var result = await dialog.ShowAsync();
        if (result != ContentDialogResult.Primary) return false;
        await dialog.DoExportAsync();
        return dialog.ExportCompleted;
    }

    private void BuildContent()
    {
        var panel = new StackPanel { Spacing = 16 };

        var formatPanel = new StackPanel { Spacing = 4 };
        formatPanel.Children.Add(new TextBlock
        {
            Text = "导出格式",
            Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"]
        });
        _formatCombo = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch, SelectedIndex = 0 };
        _formatCombo.Items.Add(new ComboBoxItem { Content = "HTML", Tag = "Html" });
        _formatCombo.Items.Add(new ComboBoxItem { Content = "Markdown (.md)", Tag = "Md" });
        _formatCombo.Items.Add(new ComboBoxItem { Content = "PDF", Tag = "Pdf" });
        formatPanel.Children.Add(_formatCombo);
        panel.Children.Add(formatPanel);

        Content = panel;
    }

    private async Task DoExportAsync()
    {
        var exportService = App.Services.GetRequiredService<IExportService>();
        var format = (_formatCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Html";

        try
        {
            switch (format)
            {
                case "Html":
                    var mdService = App.Services.GetRequiredService<IMarkdownService>();
                    await exportService.ExportAsHtmlAsync(_note, mdService, _mdStyle);
                    ExportCompleted = true;
                    break;
                case "Md":
                    await exportService.ExportAsMarkdownAsync(_note);
                    ExportCompleted = true;
                    break;
                case "Pdf":
                    await exportService.ExportAsPdfAsync(_note);
                    ExportCompleted = true;
                    break;
            }
        }
        catch { }
    }
}