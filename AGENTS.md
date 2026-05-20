# EasyNote — Agent Instructions

## Repository Structure

Two independent projects, no shared solution file:

| Directory | Project | Type | TFM |
|---|---|---|---|
| `EasyNote/` | Main WinUI 3 note-taking app | MSIX-packaged desktop app | `net10.0-windows10.0.26100.0` |
| `EasyNotePowerToyExtension/` | Windows Command Palette extension | Out-of-process COM server (MSIX) | `net9.0-windows10.0.26100.0` |

Each project builds and deploys independently. There is no solution file for the main app — build from `EasyNote/EasyNote.csproj`. The PowerToy extension has its own `.sln`.

## EasyNote (Main App)

### Architecture

- **DI**: `Microsoft.Extensions.DependencyInjection` — all services registered in `App.xaml.cs` constructor, exposed via `App.Services` (`IServiceProvider`)
- **MVVM**: `CommunityToolkit.Mvvm` — `MainViewModel` uses `[ObservableProperty]`/`[RelayCommand]` source generators. Suppress `MVVMTK0045` is intentional (partial method generation)
- **Markdown**: `Markdig` pipeline with advanced extensions, emoji, YAML front-matter, math, diagrams, and `data-line` source location attributes (used for sync scroll)
- **Preview**: WebView2 renders HTML from `MarkdownService`. Local images are inlined as base64 data URIs. Virtual host mapping `easynote.local` → `Assets/libs/`
- **Storage**: JSON metadata (`metadata.json`) + individual `.md` files in `ApplicationData.Current.LocalFolder`. Falls back to `%AppData%/EasyNote` when no package identity
- **System tray**: `TrayService` uses raw Win32 P/Invoke (subclassing, `Shell_NotifyIconW`, `RegisterHotKey`). Do not refactor the WndProc pattern lightly
- **Windows**: `MainWindow` (editor+preview), `QuickNoteWindow` (lightweight popup, pinned via `OverlappedPresenter`)

### Key Directories

| Path | Purpose |
|---|---|
| `Services/` | All service interfaces + implementations (`INoteService`, `IMarkdownService`, `ISettingsService`, `ITrayService`, `IExportService`, `IImagePickerService`) |
| `Services/UI/` | UI-specific services (`ImagePickerService`) |
| `ViewModels/` | `MainViewModel` — single ViewModel for the main window |
| `Models/` | `NoteModel`, `FolderModel`, `TreeFolderNode`, `AppMetadata` |
| `Controls/` | Custom controls (`NoteListControl`, `GridSplitter`, converters) |
| `Dialogs/` | `CrashDialog`, `ExportDialog`, `NoteDialogs`, `AboutDialog` |
| `Styles/` | `MarkdownHtmlStyle` — HTML wrapper/template for WebView2 preview |
| `Pages/` | `SettingsPage` only (navigated in-frame, not a separate window) |

### Build & Run

```powershell
# Detect platform (REQUIRED for every dotnet command)
$arch = $env:PROCESSOR_ARCHITECTURE
$Platform = if ($arch -eq 'AMD64') { 'x64' } else { $arch }

# Build (from EasyNote/ directory)
dotnet build -c Debug -p:Platform=$Platform

# Run with package identity (preferred — uses winapp CLI under the hood)
dotnet run -c Debug -p:Platform=$Platform
```

- **Always pass `-c` and `-p:Platform=`** — the project defines `<Platforms>x86;x64;ARM64</Platforms>`
- `dotnet run` auto-registers a loose-layout MSIX package via `Microsoft.Windows.SDK.BuildTools.WinApp`
- Developer Mode must be enabled on Windows

### NuGet Packages

| Package | Version | Notes |
|---|---|---|
| `Microsoft.WindowsAppSDK` | 1.8.260317003 | WinUI 3 framework |
| `CommunityToolkit.Mvvm` | 8.4.0 | Source-generated MVVM |
| `Markdig` | 0.39.1 | Markdown pipeline |
| `Microsoft.Extensions.DependencyInjection` | 9.0.5 | DI container |
| `Microsoft.Windows.SDK.BuildTools.WinApp` | 0.3.1 | `dotnet run` package identity |

### Detailed Instruction Files

The main app has 9 instruction files under `EasyNote/.github/instructions/` covering design principles, accessibility, globalization, security, performance, code quality, WinUI best practices, Windows APIs, and testing. **Read the relevant file before writing code in its scope** — see `EasyNote/AGENTS.md` for the full index and trigger conditions.

## EasyNotePowerToyExtension

### Architecture

- **Command Palette extension** running out-of-process as a COM server
- `Program.cs` hosts `Shmuelie.WinRTServer.ComServer` — **do not modify the hosting pattern**
- `EasyNotePowerToyExtension.cs` implements `IExtension` with a `[Guid]` that must match `Package.appxmanifest` CLSID in two places
- `EasyNotePowerToyExtensionCommandsProvider.cs` is the command entry point
- Uses `Microsoft.CommandPalette.Extensions` SDK (v0.9.260303001)
- Central package management via `Directory.Packages.props`
- AOT/trim analyzers enabled in Debug; `PublishTrimmed` + `IsAotCompatible` in Release

### Build & Deploy

- **Must Deploy (not just Build)** to register the MSIX package
- After deploying, run `Reload` in Command Palette to refresh extensions
- Use the `(Package)` launch profile, not `(Unpackaged)`
- Platforms: `x64;ARM64` only (no x86 — set in `Directory.Build.props`)

### Instruction Files

- `EasyNotePowerToyExtension/.github/copilot-instructions.md` — project structure, build/deploy, skills index
- `EasyNotePowerToyExtension/.github/instructions/cmdpal-extension.instructions.md` — full CmdPal extension development reference (pages, commands, content types, icons, forms, debugging)

## Conventions

- **Language**: UI strings are in Chinese (e.g., "快捷便签", "新建便签", "默认分组", "打开主窗口", "退出"). No `.resw` localization files — strings are hardcoded
- **Nullable**: enabled in both projects
- **ImplicitUsings**: enabled in main app
- **No test projects** exist currently
- **No solution file** for the main app — build from the `.csproj` directly
