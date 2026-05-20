using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using System.Runtime.InteropServices;

namespace EasyNote.Services;

public interface ITrayService
{
    void Initialize(Window mainWindow);
    void ShowMainWindow();
    void HideMainWindow();
    void RegisterHotKey();
    void UnregisterHotKey();
    void ReRegisterHotKey();
    void UpdateAutoStart(bool enabled);
}

public sealed class TrayService : ITrayService
{
    private Window? _mainWindow;
    private IntPtr _hwnd;
    private int _hotKeyId;
    private IntPtr _hIcon;
    private IntPtr _oldWndProc;
    private WndProcDelegate? _wndProc;
    private bool _trayCreated;

    private const uint WM_USER_TRAY = 0x0400 + 100;
    private const uint WM_HOTKEY = 0x0312;
    private const uint WM_DESTROY = 0x0002;
    private const uint NIM_ADD = 0x0;
    private const uint NIM_DELETE = 0x2;
    private const uint NIF_MESSAGE = 0x1;
    private const uint NIF_ICON = 0x2;
    private const uint NIF_TIP = 0x4;
    private const uint WM_LBUTTONUP = 0x0202;
    private const uint WM_RBUTTONUP = 0x0205;

    public void Initialize(Window mainWindow)
    {
        _mainWindow = mainWindow;
        _hwnd = WinRT.Interop.WindowNative.GetWindowHandle(mainWindow);
        Log($"Initialize: hwnd={_hwnd}");

        LoadIcon();
        Log($"LoadIcon: hIcon={_hIcon}");
        SubclassMainWindow();
        Log($"SubclassMainWindow: oldWndProc={_oldWndProc}");
        CreateTrayIcon();
        Log($"CreateTrayIcon: trayCreated={_trayCreated}");
        mainWindow.Closed += OnMainWindowClosed;
    }

    internal static void Log(string msg)
    {
        System.Diagnostics.Debug.WriteLine($"[TrayService] {msg}");
    }

    private void LoadIcon()
    {
        var iconPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
        _hIcon = IntPtr.Zero;
        if (System.IO.File.Exists(iconPath))
            _hIcon = ExtractIconW(IntPtr.Zero, iconPath, 0);
        if (_hIcon == IntPtr.Zero)
            _hIcon = LoadIcon(IntPtr.Zero, 32512);
    }

    private void SubclassMainWindow()
    {
        _wndProc = CustomWndProc;
        IntPtr newProc = Marshal.GetFunctionPointerForDelegate(_wndProc);
        _oldWndProc = SetWindowLongPtr(_hwnd, GWLP_WNDPROC, newProc);
    }

    private IntPtr CustomWndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == WM_USER_TRAY)
        {
            var mouseMsg = (uint)(lParam.ToInt64() & 0xFFFF);
            if (mouseMsg == WM_LBUTTONUP)
            {
                ShowMainWindow();
                return IntPtr.Zero;
            }
            else if (mouseMsg == WM_RBUTTONUP)
            {
                ShowContextMenu();
                return IntPtr.Zero;
            }
        }
        else if (msg == WM_HOTKEY)
        {
            OpenQuickNote();
            return IntPtr.Zero;
        }

        return CallWindowProcW(_oldWndProc, hWnd, msg, wParam, lParam);
    }

    private void CreateTrayIcon()
    {
        var nid = new NOTIFYICONDATAW
        {
            cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATAW>(),
            hWnd = _hwnd,
            uID = 1,
            uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP,
            uCallbackMessage = WM_USER_TRAY,
            hIcon = _hIcon,
            szTip = "EasyNote"
        };
        Shell_NotifyIconW(NIM_ADD, ref nid);
        _trayCreated = true;
    }

    private void RemoveTrayIcon()
    {
        if (!_trayCreated) return;
        var nid = new NOTIFYICONDATAW
        {
            cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATAW>(),
            hWnd = _hwnd,
            uID = 1
        };
        Shell_NotifyIconW(NIM_DELETE, ref nid);
        _trayCreated = false;
    }

    private void ShowContextMenu()
    {
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        var hotKeyText = settingsService.Settings.QuickNoteHotKey.DisplayText;

        GetCursorPos(out var pt);
        SetForegroundWindow(_hwnd);

        var menu = CreatePopupMenu();
        AppendMenuW(menu, 0, 1, "打开主窗口");
        AppendMenuW(menu, 0, 2, $"快捷便签 ({hotKeyText})");
        AppendMenuW(menu, 0x800, 0, null);
        AppendMenuW(menu, 0, 3, "退出");

        var cmd = TrackPopupMenu(menu, 0x100, pt.X, pt.Y, 0, _hwnd, IntPtr.Zero);
        DestroyMenu(menu);

        switch (cmd)
        {
            case 1: ShowMainWindow(); break;
            case 2: OpenQuickNote(); break;
            case 3:
                RemoveTrayIcon();
                UnregisterHotKey();
                RestoreWndProc();
                System.Environment.Exit(0);
                break;
        }
    }

    private void OnMainWindowClosed(object sender, WindowEventArgs args)
    {
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        if (settingsService.Settings.MinimizeToTray)
        {
            args.Handled = true;
            HideMainWindow();
        }
    }

    public void ShowMainWindow()
    {
        if (_mainWindow is null) return;
        _mainWindow.AppWindow.Show();
        _mainWindow.Activate();
    }

    public void HideMainWindow()
    {
        _mainWindow?.AppWindow.Hide();
    }

    public void RegisterHotKey()
    {
        _hotKeyId = 1;
        var settingsService = App.Services.GetRequiredService<ISettingsService>();
        var hk = settingsService.Settings.QuickNoteHotKey;
        RegisterHotKey(_hwnd, _hotKeyId, hk.Modifiers, hk.Key);
    }

    public void UnregisterHotKey()
    {
        UnregisterHotKey(_hwnd, _hotKeyId);
    }

    public void ReRegisterHotKey()
    {
        UnregisterHotKey();
        RegisterHotKey();
    }

    public void UpdateAutoStart(bool enabled)
    {
        try
        {
            var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run", true);
            if (key is null) return;
            if (enabled)
            {
                var exePath = Environment.ProcessPath ?? System.Reflection.Assembly.GetExecutingAssembly().Location;
                key.SetValue("EasyNote", $"\"{exePath}\"");
            }
            else
            {
                key.DeleteValue("EasyNote", false);
            }
            key.Close();
        }
        catch { }
    }

    private void OpenQuickNote()
    {
        _mainWindow?.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.High, () =>
        {
            var win = new QuickNoteWindow();
            win.AppWindow.Show();
            win.Activate();
        });
    }

    private void RestoreWndProc()
    {
        if (_oldWndProc != IntPtr.Zero)
        {
            SetWindowLongPtr(_hwnd, GWLP_WNDPROC, _oldWndProc);
            _oldWndProc = IntPtr.Zero;
        }
    }

    private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    private IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong)
    {
        if (IntPtr.Size == 8)
            return SetWindowLongPtr64(hWnd, nIndex, dwNewLong);
        return new IntPtr(SetWindowLongPtr32(hWnd, nIndex, dwNewLong.ToInt32()));
    }

    #region Win32

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATAW
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X, Y; }

    private const int GWLP_WNDPROC = -4;

    [DllImport("user32.dll")]
    private static extern IntPtr CallWindowProcW(IntPtr lpPrevWndFunc, IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern int SetWindowLongPtr32(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr ExtractIconW(IntPtr hInst, string lpszExeFileName, int nIconIndex);

    [DllImport("user32.dll")]
    private static extern IntPtr LoadIcon(IntPtr hInstance, int lpIconName);

    [DllImport("shell32.dll")]
    private static extern bool Shell_NotifyIconW(uint dwMessage, ref NOTIFYICONDATAW pnid);

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool AppendMenuW(IntPtr hMenu, uint uFlags, uint uIDNewItem, string? lpNewItem);

    [DllImport("user32.dll")]
    private static extern bool DestroyMenu(IntPtr hMenu);

    [DllImport("user32.dll")]
    private static extern int TrackPopupMenu(IntPtr hMenu, uint uFlags, int x, int y, int nReserved, IntPtr hWnd, IntPtr prcRect);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT lpPoint);

    #endregion
}
