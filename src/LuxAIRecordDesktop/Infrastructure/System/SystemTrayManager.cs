using global::System.Drawing;
using global::System.IO;
using global::System.Windows;
using LuxAI.Record.Desktop.Core.ViewModels;
using LuxAI.Record.Desktop.Shell;

namespace LuxAI.Record.Desktop.Infrastructure.System;

public class SystemTrayManager
{
    private const string AppIconRelativePath = "Assets\\AppIcon.ico";

    private global::System.Windows.Forms.NotifyIcon? _notifyIcon;
    private Icon? _trayIcon;
    private Window? _mainWindow;
    private Action? _openSettings;

    public bool Initialize(Window mainWindow, MainWindowViewModel viewModel, Action? openSettings = null)
    {
        _mainWindow = mainWindow;
        _openSettings = openSettings;

        try
        {
            _notifyIcon = new global::System.Windows.Forms.NotifyIcon
            {
                Text = "LuxAI Record",
                Visible = false,
            };

            _trayIcon = TryLoadApplicationIcon();
            if (_trayIcon != null)
            {
                _notifyIcon.Icon = _trayIcon;
            }

            _notifyIcon.DoubleClick += (_, _) => ShowMainWindow();

            var menu = new global::System.Windows.Forms.ContextMenuStrip();

            var openItem = new global::System.Windows.Forms.ToolStripMenuItem("M\u1EDF LuxAI Record");
            openItem.Click += (_, _) => ShowMainWindow();
            menu.Items.Add(openItem);

            var microphoneStatusItem = new global::System.Windows.Forms.ToolStripMenuItem("Microphone \u006c\u0075\u00f4n l\u1eafng nghe")
            {
                Enabled = false,
            };
            menu.Items.Add(microphoneStatusItem);

            if (_openSettings != null)
            {
                var settingsItem = new global::System.Windows.Forms.ToolStripMenuItem("C\u00E0i \u0111\u1EB7t");
                settingsItem.Click += (_, _) =>
                {
                    if (_mainWindow != null)
                    {
                        _mainWindow.Dispatcher.Invoke(_openSettings);
                    }
                };
                menu.Items.Add(settingsItem);
            }

            menu.Items.Add(new global::System.Windows.Forms.ToolStripSeparator());

            var exitItem = new global::System.Windows.Forms.ToolStripMenuItem("Tho\u00E1t");
            exitItem.Click += (_, _) => RequestExit();
            menu.Items.Add(exitItem);

            _notifyIcon.ContextMenuStrip = menu;
            return true;
        }
        catch
        {
            _notifyIcon?.Dispose();
            _notifyIcon = null;
            _trayIcon?.Dispose();
            _trayIcon = null;
            return false;
        }
    }

    public void Show()
    {
        if (_notifyIcon != null)
        {
            _notifyIcon.Visible = true;
        }
    }

    public void Hide()
    {
        if (_notifyIcon != null)
        {
            _notifyIcon.Visible = false;
        }
    }

    private static Icon? TryLoadApplicationIcon()
    {
        try
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, AppIconRelativePath);
            if (File.Exists(iconPath))
            {
                return new Icon(iconPath);
            }

            var executablePath = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(executablePath) && File.Exists(executablePath))
            {
                return Icon.ExtractAssociatedIcon(executablePath);
            }
        }
        catch
        {
        }

        return null;
    }

    private void ShowMainWindow()
    {
        if (_mainWindow == null)
        {
            return;
        }

        _mainWindow.Dispatcher.Invoke(() =>
        {
            _mainWindow.Show();
            _mainWindow.WindowState = WindowState.Normal;
            _mainWindow.Activate();
        });
    }

    private void RequestExit()
    {
        if (_mainWindow is not MainWindow window)
        {
            return;
        }

        window.SetExitingAndShutdown();
    }

    public void Dispose()
    {
        _notifyIcon?.Dispose();
        _notifyIcon = null;

        _trayIcon?.Dispose();
        _trayIcon = null;

        _mainWindow = null;
    }
}
