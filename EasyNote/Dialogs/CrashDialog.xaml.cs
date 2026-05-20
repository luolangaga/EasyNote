using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;

namespace EasyNote.Dialogs;

public sealed partial class CrashDialog : ContentDialog
{
    private readonly string _fullLog;

    public CrashDialog(string exceptionType, string message, string stackTrace, string fullLog)
    {
        _fullLog = fullLog;
        InitializeComponent();
        ExceptionTypeText.Text = exceptionType;
        ExceptionMessageText.Text = message;
        StackTraceText.Text = string.IsNullOrEmpty(stackTrace) ? "（无堆栈信息）" : stackTrace;
    }

    private CrashDialog(XamlRoot xamlRoot, string exceptionType, string message, string stackTrace, string fullLog)
        : this(exceptionType, message, stackTrace, fullLog)
    {
        XamlRoot = xamlRoot;
    }

    public static async Task ShowAsync(XamlRoot xamlRoot, Exception ex)
    {
        var exceptionType = ex.GetType().FullName ?? "Unknown";
        var message = ex.Message ?? "无错误信息";
        var stackTrace = ex.StackTrace ?? "";
        var fullLog = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]\n类型: {exceptionType}\n信息: {message}\n\n堆栈:\n{stackTrace}";

        if (ex.InnerException is not null)
        {
            fullLog += $"\n\n内部异常:\n类型: {ex.InnerException.GetType().FullName}\n信息: {ex.InnerException.Message}\n堆栈:\n{ex.InnerException.StackTrace}";
        }

        var dialog = new CrashDialog(xamlRoot, exceptionType, message, stackTrace, fullLog);

        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Primary)
        {
            try
            {
                var dp = new DataPackage();
                dp.SetText(fullLog);
                Clipboard.SetContent(dp);
                Clipboard.Flush();
            }
            catch { }
        }
    }
}
