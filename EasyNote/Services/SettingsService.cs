namespace EasyNote.Services;

public enum QuickNoteSaveMode
{
    Ask,
    SaveToDefault,
    Discard
}

public enum MdStyle
{
    GitHub,
    Fresh,
    Classic
}

public sealed class AppSettings
{
    public bool MinimizeToTray { get; set; } = true;
    public bool AutoStart { get; set; } = false;
    public QuickNoteSaveMode QuickNoteSaveMode { get; set; } = QuickNoteSaveMode.Ask;
    public string QuickNoteDefaultFolderId { get; set; } = string.Empty;
    public HotKeyConfig QuickNoteHotKey { get; set; } = new() { Modifiers = 2, Key = 0x54 };
    public int QuickNoteWidth { get; set; } = 400;
    public int QuickNoteHeight { get; set; } = 500;
    public MdStyle MdStyle { get; set; } = MdStyle.GitHub;
    public string MainWindowBackground { get; set; } = string.Empty;
    public string QuickNoteBackground { get; set; } = string.Empty;
    public int AppTheme { get; set; }
}

public sealed class HotKeyConfig
{
    public uint Modifiers { get; set; } = 2;
    public uint Key { get; set; } = 0x54;

    public string DisplayText
    {
        get
        {
            var parts = new List<string>();
            if ((Modifiers & 0x0001) != 0) parts.Add("Alt");
            if ((Modifiers & 0x0002) != 0) parts.Add("Ctrl");
            if ((Modifiers & 0x0004) != 0) parts.Add("Shift");
            if ((Modifiers & 0x0008) != 0) parts.Add("Win");
            parts.Add(KeyToString(Key));
            return string.Join("+", parts);
        }
    }

    private static string KeyToString(uint vk)
    {
        if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
        if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
        return vk switch
        {
            0x0D => "Enter", 0x1B => "Esc", 0x20 => "Space",
            0x21 => "PageUp", 0x22 => "PageDown", 0x23 => "End", 0x24 => "Home",
            0x25 => "Left", 0x26 => "Up", 0x27 => "Right", 0x28 => "Down",
            0x2D => "Insert", 0x2E => "Delete",
            0x70 => "F1", 0x71 => "F2", 0x72 => "F3", 0x73 => "F4",
            0x74 => "F5", 0x75 => "F6", 0x76 => "F7", 0x77 => "F8",
            0x78 => "F9", 0x79 => "F10", 0x7A => "F11", 0x7B => "F12",
            _ => $"0x{vk:X2}"
        };
    }
}

public interface ISettingsService
{
    AppSettings Settings { get; }
    Task SaveAsync();
}

public sealed class SettingsService : ISettingsService
{
    private readonly string _settingsPath;
    private AppSettings? _settings;

    public AppSettings Settings => _settings ??= Load();

    public SettingsService()
    {
        try
        {
            var basePath = Windows.Storage.ApplicationData.Current.LocalFolder.Path;
            _settingsPath = Path.Combine(basePath, "appsettings.json");
        }
        catch
        {
            _settingsPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "EasyNote", "appsettings.json");
        }
    }

    private AppSettings Load()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                var json = File.ReadAllText(_settingsPath);
                return System.Text.Json.JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch { }
        return new AppSettings();
    }

    public async Task SaveAsync()
    {
        try
        {
            var json = System.Text.Json.JsonSerializer.Serialize(_settings, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(_settingsPath, json);
        }
        catch { }
    }
}
