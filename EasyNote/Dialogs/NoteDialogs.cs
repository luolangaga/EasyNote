using EasyNote.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyNote.Dialogs;

public static class NoteDialogs
{
    public static async Task<bool> ConfirmDeleteAsync(XamlRoot xamlRoot, string noteTitle)
    {
        var dialog = new ContentDialog
        {
            Title = "删除便签",
            Content = $"确定要删除「{noteTitle}」吗？",
            PrimaryButtonText = "删除",
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = xamlRoot
        };
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    public static async Task<string?> InputRenameAsync(XamlRoot xamlRoot, string currentTitle)
    {
        var input = new TextBox
        {
            Text = currentTitle,
            AcceptsReturn = false,
            PlaceholderText = "输入便签标题"
        };

        var dialog = new ContentDialog
        {
            Title = "重命名便签",
            Content = input,
            PrimaryButtonText = "确定",
            CloseButtonText = "取消",
            XamlRoot = xamlRoot
        };

        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(input.Text))
            return input.Text.Trim();
        return null;
    }

    public static async Task<string?> InputFolderNameAsync(XamlRoot xamlRoot, string title = "新建分组", string placeholder = "输入分组名称")
    {
        var input = new TextBox { PlaceholderText = placeholder, AcceptsReturn = false };
        var dialog = new ContentDialog
        {
            Title = title,
            Content = input,
            PrimaryButtonText = "创建",
            CloseButtonText = "取消",
            XamlRoot = xamlRoot
        };
        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(input.Text))
            return input.Text.Trim();
        return null;
    }

    public static async Task<string?> InputRenameFolderAsync(XamlRoot xamlRoot, string currentName)
    {
        var input = new TextBox { Text = currentName, AcceptsReturn = false };
        var dialog = new ContentDialog
        {
            Title = "重命名分组",
            Content = input,
            PrimaryButtonText = "确定",
            CloseButtonText = "取消",
            XamlRoot = xamlRoot
        };
        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(input.Text))
            return input.Text.Trim();
        return null;
    }

    public static async Task<bool> ConfirmDeleteFolderAsync(XamlRoot xamlRoot)
    {
        var dialog = new ContentDialog
        {
            Title = "删除分组",
            Content = "确定要删除此分组吗？分组内的便签将移至默认分组。",
            PrimaryButtonText = "删除",
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = xamlRoot
        };
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }
}