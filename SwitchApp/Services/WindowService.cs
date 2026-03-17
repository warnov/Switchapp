using System.Diagnostics;
using System.Runtime.InteropServices;

namespace SwitchApp.Services;

public sealed class WindowService
{
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    private const int SW_RESTORE = 9;

    public bool FocusWindow(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero)
            return false;

        if (IsIconic(hWnd))
            ShowWindow(hWnd, SW_RESTORE);

        // Attach to the foreground thread so SetForegroundWindow succeeds
        IntPtr foreground = GetForegroundWindow();
        uint foregroundThread = GetWindowThreadProcessId(foreground, out _);
        uint currentThread = GetCurrentThreadId();

        if (foregroundThread != currentThread)
            AttachThreadInput(foregroundThread, currentThread, true);

        bool result = SetForegroundWindow(hWnd);

        if (foregroundThread != currentThread)
            AttachThreadInput(foregroundThread, currentThread, false);

        return result;
    }

    public List<ProcessDisplayInfo> GetRunningApps()
    {
        var apps = new List<ProcessDisplayInfo>();

        foreach (var proc in Process.GetProcesses())
        {
            try
            {
                if (proc.MainWindowHandle != IntPtr.Zero && !string.IsNullOrWhiteSpace(proc.MainWindowTitle))
                {
                    string? filePath = null;
                    try { filePath = proc.MainModule?.FileName; } catch { }

                    apps.Add(new ProcessDisplayInfo
                    {
                        ProcessId = proc.Id,
                        ProcessName = proc.ProcessName,
                        WindowTitle = proc.MainWindowTitle,
                        MainWindowHandle = proc.MainWindowHandle,
                        FilePath = filePath
                    });
                }
            }
            catch
            {
                // skip processes we can't access
            }
        }

        return apps.OrderBy(a => a.WindowTitle).ToList();
    }

    public bool IsProcessRunning(int processId)
    {
        try
        {
            var proc = Process.GetProcessById(processId);
            return !proc.HasExited && proc.MainWindowHandle != IntPtr.Zero;
        }
        catch
        {
            return false;
        }
    }

    public IntPtr GetMainWindowHandle(int processId)
    {
        try
        {
            var proc = Process.GetProcessById(processId);
            return proc.MainWindowHandle;
        }
        catch
        {
            return IntPtr.Zero;
        }
    }
}

public class ProcessDisplayInfo
{
    public int ProcessId { get; set; }
    public string ProcessName { get; set; } = string.Empty;
    public string WindowTitle { get; set; } = string.Empty;
    public IntPtr MainWindowHandle { get; set; }
    public string? FilePath { get; set; }

    public string DisplayText => $"{WindowTitle}  ({ProcessName})";
}
