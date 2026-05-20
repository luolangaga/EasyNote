using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyNote.Dialogs;

public static class AboutDialog
{
    public static async Task ShowAsync(XamlRoot xamlRoot)
    {
        var storagePath = App.Services.GetRequiredService<Services.INoteService>().GetStoragePath();

        var panel = new StackPanel { Spacing = 12 };

        var title = new TextBlock
        {
            Text = "EasyNote v1.0.0",
            Style = (Style)Application.Current.Resources["SubtitleTextBlockStyle"],
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var desc = new TextBlock
        {
            Text = "一款简洁优雅的 Markdown 便签应用\n基于 WinUI 3 & Windows App SDK 构建\n支持分组管理、标签筛选、实时预览、本地图片",
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"]
        };

        var divider1 = new Border
        {
            Height = 1,
            Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["DividerStrokeColorDefaultBrush"],
            Margin = new Thickness(0, 4, 0, 4)
        };

        var tech = new TextBlock
        {
            Text = "技术栈",
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
        };

        var techDetail = new TextBlock
        {
            Text = "• WinUI 3 (Windows App SDK 1.8)\n• CommunityToolkit.Mvvm\n• Markdig (Markdown 解析)\n• WebView2 (预览渲染)\n• .NET 10 / C# 13",
            Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
            TextWrapping = TextWrapping.Wrap
        };

        var divider2 = new Border
        {
            Height = 1,
            Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["DividerStrokeColorDefaultBrush"],
            Margin = new Thickness(0, 4, 0, 4)
        };

        var openSource = new TextBlock
        {
            Text = "本项目开源于 GitHub，欢迎贡献代码和反馈问题！",
            Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
            TextWrapping = TextWrapping.Wrap
        };

        var license = new TextBlock
        {
            Text = "MIT License",
            Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorTertiaryBrush"],
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var storage = new TextBlock
        {
            Text = $"数据存储：{storagePath}",
            Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorTertiaryBrush"],
            TextWrapping = TextWrapping.Wrap
        };

        panel.Children.Add(title);
        panel.Children.Add(desc);
        panel.Children.Add(divider1);
        panel.Children.Add(tech);
        panel.Children.Add(techDetail);
        panel.Children.Add(divider2);
        panel.Children.Add(openSource);
        panel.Children.Add(license);
        panel.Children.Add(storage);

        var dialog = new ContentDialog
        {
            Title = "关于 EasyNote",
            Content = new ScrollViewer { Content = panel },
            CloseButtonText = "关闭",
            XamlRoot = xamlRoot
        };

        await dialog.ShowAsync();
    }
}