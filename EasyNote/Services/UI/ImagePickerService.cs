using Windows.Storage.Pickers;
using WinRT;

namespace EasyNote.Services.UI;

public interface IImagePickerService
{
    Task<string?> PickImageAsync(IntPtr windowHandle);
}

public sealed class ImagePickerService : IImagePickerService
{
    public async Task<string?> PickImageAsync(IntPtr windowHandle)
    {
        var picker = new FileOpenPicker();
        picker.ViewMode = PickerViewMode.Thumbnail;
        picker.SuggestedStartLocation = PickerLocationId.PicturesLibrary;
        picker.FileTypeFilter.Add(".jpg");
        picker.FileTypeFilter.Add(".jpeg");
        picker.FileTypeFilter.Add(".png");
        picker.FileTypeFilter.Add(".gif");
        picker.FileTypeFilter.Add(".bmp");
        picker.FileTypeFilter.Add(".webp");

        var hwnd = windowHandle;
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

        var file = await picker.PickSingleFileAsync();
        return file?.Path;
    }
}