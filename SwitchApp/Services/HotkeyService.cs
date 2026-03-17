using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace SwitchApp.Services;

public sealed class HotkeyService : IDisposable
{
    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_SHIFT = 0x0004;

    public const int SlotCount = 5;

    // Hotkey IDs: 9000..9004
    private const int HOTKEY_ID_BASE = 9000;

    // VK codes for S, T, U, V, W
    private static readonly uint[] VKeys = [0x53, 0x54, 0x55, 0x56, 0x57];

    private IntPtr _windowHandle;
    private HwndSource? _source;
    private readonly bool[] _registered = new bool[SlotCount];

    /// <summary>
    /// Fired when one of the 5 hotkeys is pressed. The int argument is the slot index (0-4).
    /// </summary>
    public event Action<int>? HotkeyPressed;

    public bool Register(IntPtr windowHandle)
    {
        _windowHandle = windowHandle;
        _source = HwndSource.FromHwnd(windowHandle);
        _source?.AddHook(HwndHook);

        bool allOk = true;
        for (int i = 0; i < SlotCount; i++)
        {
            _registered[i] = RegisterHotKey(
                _windowHandle,
                HOTKEY_ID_BASE + i,
                MOD_CONTROL | MOD_ALT | MOD_SHIFT,
                VKeys[i]);

            if (!_registered[i])
                allOk = false;
        }
        return allOk;
    }

    public static string GetShortcutLabel(int slotIndex)
    {
        char key = (char)('S' + slotIndex); // S, T, U, V, W
        return $"Ctrl+Alt+Shift+{key}";
    }

    private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WM_HOTKEY = 0x0312;
        if (msg == WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            int slot = id - HOTKEY_ID_BASE;
            if (slot >= 0 && slot < SlotCount)
            {
                HotkeyPressed?.Invoke(slot);
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            if (_registered[i])
            {
                UnregisterHotKey(_windowHandle, HOTKEY_ID_BASE + i);
                _registered[i] = false;
            }
        }
        _source?.RemoveHook(HwndHook);
        _source = null;
    }
}
