using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using SwitchApp.Services;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;
using Application = System.Windows.Application;
using Button = System.Windows.Controls.Button;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using MessageBox = System.Windows.MessageBox;

namespace SwitchApp;

public partial class MainWindow : Window
{
    private readonly WindowService _windowService = new();
    private readonly HotkeyService _hotkeyService = new();
    private List<ProcessDisplayInfo> _allApps = [];

    private readonly ProcessDisplayInfo?[] _slots = new ProcessDisplayInfo?[HotkeyService.SlotCount];
    private int _activeSlot = -1;

    private Button[] _slotButtons = [];
    private TextBlock[] _slotLabels = [];

    private Forms.NotifyIcon? _trayIcon;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
        StateChanged += MainWindow_StateChanged;
        InitializeTrayIcon();
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        _slotButtons = [Slot0, Slot1, Slot2, Slot3, Slot4];
        _slotLabels = [Slot0Label, Slot1Label, Slot2Label, Slot3Label, Slot4Label];

        var helper = new WindowInteropHelper(this);
        if (!_hotkeyService.Register(helper.Handle))
        {
            MessageBox.Show(
                "Could not register one or more global hotkeys.\n" +
                "Another application may already be using them.",
                "SwitchApp", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        _hotkeyService.HotkeyPressed += OnHotkeyPressed;
        RefreshAppList();
        UpdateSlotVisuals();
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _hotkeyService.Dispose();
        _trayIcon?.Dispose();
        _trayIcon = null;
    }

    private void InitializeTrayIcon()
    {
        string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "switchapp.ico");
        Drawing.Icon icon = File.Exists(icoPath)
            ? new Drawing.Icon(icoPath)
            : Drawing.SystemIcons.Application;

        _trayIcon = new Forms.NotifyIcon
        {
            Icon = icon,
            Text = "SwitchApp",
            Visible = true
        };

        _trayIcon.DoubleClick += (_, _) => RestoreFromTray();

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open SwitchApp", null, (_, _) => RestoreFromTray());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) =>
        {
            _trayIcon.Visible = false;
            Application.Current.Shutdown();
        });
        _trayIcon.ContextMenuStrip = menu;
    }

    private void MainWindow_StateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            Hide();
            ShowInTaskbar = false;
        }
    }

    private void RestoreFromTray()
    {
        Show();
        ShowInTaskbar = true;
        WindowState = WindowState.Normal;
        Activate();
    }

    private void OnHotkeyPressed(int slotIndex)
    {
        Dispatcher.Invoke(() =>
        {
            var app = _slots[slotIndex];

            if (app == null)
            {
                _activeSlot = slotIndex;
                UpdateSlotVisuals();
                ActiveSlotText.Text = $"Slot {slotIndex + 1} is empty \u2014 pick an app from the list.";
                ShowSelector();
                return;
            }

            if (!_windowService.IsProcessRunning(app.ProcessId))
            {
                _slots[slotIndex] = null;
                _activeSlot = slotIndex;
                UpdateSlotVisuals();
                StatusText.Text = $"Slot {slotIndex + 1}: app is no longer running. Pick a new one.";
                ShowSelector();
                return;
            }

            IntPtr handle = _windowService.GetMainWindowHandle(app.ProcessId);
            if (handle == IntPtr.Zero)
                handle = app.MainWindowHandle;

            if (!_windowService.FocusWindow(handle))
            {
                _slots[slotIndex] = null;
                _activeSlot = slotIndex;
                UpdateSlotVisuals();
                StatusText.Text = $"Could not focus {app.WindowTitle}. Pick a new app for Slot {slotIndex + 1}.";
                ShowSelector();
            }
        });
    }

    private void ShowSelector()
    {
        RefreshAppList();
        RestoreFromTray();
    }

    private void RefreshAppList()
    {
        _allApps = _windowService.GetRunningApps()
            .Where(a => a.ProcessId != Environment.ProcessId)
            .ToList();

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        string filter = FilterTextBox.Text.Trim();
        if (string.IsNullOrEmpty(filter))
        {
            AppListBox.ItemsSource = _allApps;
        }
        else
        {
            AppListBox.ItemsSource = _allApps
                .Where(a => a.WindowTitle.Contains(filter, StringComparison.OrdinalIgnoreCase)
                         || a.ProcessName.Contains(filter, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }

    private void FilterTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyFilter();
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshAppList();
    }

    private void Slot_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tagStr && int.TryParse(tagStr, out int idx))
        {
            _activeSlot = idx;
            UpdateSlotVisuals();
            ActiveSlotText.Text = $"Assigning to Slot {idx + 1} ({HotkeyService.GetShortcutLabel(idx)}). Select an app below.";
            SelectButton.IsEnabled = AppListBox.SelectedItem != null;
        }
    }

    private void AppListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        SelectButton.IsEnabled = _activeSlot >= 0 && AppListBox.SelectedItem != null;
    }

    private void AppListBox_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (AppListBox.SelectedItem is ProcessDisplayInfo && _activeSlot >= 0)
            ConfirmSelection();
    }

    private void SelectButton_Click(object sender, RoutedEventArgs e)
    {
        ConfirmSelection();
    }

    private void ConfirmSelection()
    {
        if (_activeSlot < 0 || AppListBox.SelectedItem is not ProcessDisplayInfo info)
            return;

        _slots[_activeSlot] = info;

        StatusText.Text = $"Slot {_activeSlot + 1} \u2192 {info.WindowTitle} ({info.ProcessName})";

        _activeSlot = -1;
        UpdateSlotVisuals();
        ActiveSlotText.Text = "Click a slot above to assign an app.";

        bool anyEmpty = _slots.Any(s => s == null);
        if (!anyEmpty)
        {
            StatusText.Text = "All slots assigned. Use the shortcuts to switch focus!";
            WindowState = WindowState.Minimized;
        }
    }

    private void UpdateSlotVisuals()
    {
        var primaryBrush = (SolidColorBrush)FindResource("PrimaryBrush");
        var normalBorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#555"));

        for (int i = 0; i < HotkeyService.SlotCount; i++)
        {
            var app = _slots[i];
            _slotLabels[i].Text = app != null
                ? TruncateText(app.WindowTitle, 14)
                : "(empty)";

            _slotLabels[i].Foreground = app != null
                ? (SolidColorBrush)FindResource("TextBrush")
                : (SolidColorBrush)FindResource("SecondaryTextBrush");

            if (i == _activeSlot)
            {
                _slotButtons[i].BorderBrush = primaryBrush;
                _slotButtons[i].BorderThickness = new Thickness(2);
            }
            else
            {
                _slotButtons[i].BorderBrush = normalBorderBrush;
                _slotButtons[i].BorderThickness = new Thickness(1);
            }
        }

        SelectButton.Content = _activeSlot >= 0
            ? $"Assign to Slot {_activeSlot + 1}"
            : "Assign to Slot";
    }

    private static string TruncateText(string text, int maxLength)
    {
        return text.Length <= maxLength ? text : string.Concat(text.AsSpan(0, maxLength - 1), "\u2026");
    }
}
