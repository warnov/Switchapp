# SwitchApp

A lightweight Windows desktop app that lets you assign up to **5 running applications** to quick-switch slots, each with its own global keyboard shortcut. Press the shortcut from anywhere and the assigned app instantly gets focus.

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4) ![WPF](https://img.shields.io/badge/UI-WPF-blue) ![Windows](https://img.shields.io/badge/platform-Windows-0078D4)

## How it works

1. **Launch SwitchApp** — a dark-themed window lists every running app that has a visible window.
2. **Click a slot** (1–5) at the top of the panel.
3. **Select an app** from the list below (filter by name if needed) and click **Assign to Slot**.
4. **Press the global shortcut** from anywhere to bring that app to the foreground.

| Slot | Shortcut |
|------|----------|
| 1 | `Ctrl + Alt + Shift + S` |
| 2 | `Ctrl + Alt + Shift + T` |
| 3 | `Ctrl + Alt + Shift + U` |
| 4 | `Ctrl + Alt + Shift + V` |
| 5 | `Ctrl + Alt + Shift + W` |

If an assigned app is closed, pressing its shortcut will re-open the selector so you can pick a new one.

## Project structure

```
SwitchApp/
├── SwitchApp.csproj              # .NET 8 WPF project
├── App.xaml / App.xaml.cs        # Application entry point & theme resources
├── MainWindow.xaml               # UI: slot bar, filter, app list, assign button
├── MainWindow.xaml.cs            # Core logic: slot management, hotkey handling
└── Services/
    ├── HotkeyService.cs          # Global hotkey registration (Win32 RegisterHotKey)
    └── WindowService.cs          # Process enumeration & window focus (Win32 SetForegroundWindow)
```

## Requirements

- Windows 10 or later
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## Build & Run

```bash
dotnet build SwitchApp/SwitchApp.csproj
dotnet run --project SwitchApp
```

## Technical details

- **Global hotkeys** are registered via the Win32 `RegisterHotKey` / `UnregisterHotKey` APIs. A `WndProc` hook (`HwndSource.AddHook`) listens for `WM_HOTKEY` messages.
- **Window focus** uses `SetForegroundWindow` combined with `AttachThreadInput` to bypass the foreground-lock restriction that Windows enforces on background processes.
- **Process enumeration** filters `Process.GetProcesses()` to entries with a non-zero `MainWindowHandle` and a window title, excluding SwitchApp itself.

## License

MIT
