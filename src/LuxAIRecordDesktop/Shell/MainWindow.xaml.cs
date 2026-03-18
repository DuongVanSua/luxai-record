using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using LuxAI.Record.Desktop.Core.Models;
using LuxAI.Record.Desktop.Core.ViewModels;
using LuxAI.Record.Desktop.Features.Dialogs;
using LuxAI.Record.Desktop.Infrastructure.System;

namespace LuxAI.Record.Desktop.Shell;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly SystemTrayManager _systemTrayManager;
    private bool _playerSliderInteraction;
    private bool _isExiting;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainWindowViewModel();
        _viewModel.RenameRecordingPrompt = ShowRenameRecordingDialog;
        DataContext = _viewModel;

        _systemTrayManager = new SystemTrayManager();
        var trayAvailable = _systemTrayManager.Initialize(this, _viewModel, openSettings: OpenSettings);
        settingsPanel.Closed += SettingsPanel_Closed;
        TrySetWindowIcon();

        Loaded += (_, _) =>
        {
            var executablePath = Environment.ProcessPath ?? "";
            var isDevelopmentRun = executablePath.Contains("bin\\Debug", StringComparison.OrdinalIgnoreCase)
                || executablePath.Contains("bin/Debug", StringComparison.OrdinalIgnoreCase)
                || executablePath.Contains("bin\\Release", StringComparison.OrdinalIgnoreCase)
                || executablePath.Contains("dotnet", StringComparison.OrdinalIgnoreCase);

            if (!isDevelopmentRun && trayAvailable && App.MinimizeToTrayOnStartup)
            {
                Hide();
                _systemTrayManager.Show();
            }
            else
            {
                Activate();
                Focus();
            }
        };
    }


    private void TrySetWindowIcon()
    {
        try
        {
            var iconPath = global::System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.png");
            if (global::System.IO.File.Exists(iconPath))
            {
                Icon = new BitmapImage(new Uri(iconPath, UriKind.Absolute));
            }
        }
        catch
        {
        }
    }
    private void OpenSettings()
    {
        if (!IsVisible)
        {
            Show();
        }

        if (!IsActive)
        {
            Activate();
        }

        settingsOverlay.Visibility = Visibility.Visible;
        settingsPanel.LoadFromApp();
    }

    private void BtnSettings_Click(object sender, RoutedEventArgs e)
    {
        OpenSettings();
    }

    private void SettingsPanel_Closed(bool saved)
    {
        settingsOverlay.Visibility = Visibility.Collapsed;
        if (saved)
        {
            _viewModel.RefreshVoiceApi();
            _viewModel.RefreshRecordingsDir();
            _viewModel.RefreshSelectedMicrophone();
        }
    }

    private void SettingsOverlay_BackgroundClick(object sender, MouseButtonEventArgs e)
    {
        settingsOverlay.Visibility = Visibility.Collapsed;
    }

    private void SettingsOverlay_CardClick(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
    }

    private string? ShowRenameRecordingDialog(string currentName)
    {
        var dialog = new RenameRecordingDialog(currentName) { Owner = this };
        return dialog.ShowDialog() == true ? dialog.NewName : null;
    }

    private void LvFiles_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (_viewModel.SelectedRecording != null)
        {
            _viewModel.PlayFileCommand.Execute(_viewModel.SelectedRecording);
        }
    }

    private void PlayerSlider_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _playerSliderInteraction = true;
        _viewModel.PausePositionUpdates();
    }

    private void PlayerSlider_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_playerSliderInteraction && sender is Slider slider)
        {
            _playerSliderInteraction = false;
            _viewModel.ResumePositionUpdatesAndSeek(slider.Value);
        }
    }

    private void PlayerSlider_LostMouseCapture(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_playerSliderInteraction && sender is Slider slider)
        {
            _playerSliderInteraction = false;
            _viewModel.ResumePositionUpdatesAndSeek(slider.Value);
        }
    }

    private void ListViewItem_RightClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not global::System.Windows.Controls.ListViewItem item || item.DataContext is not AudioRecordingItem recording)
        {
            return;
        }

        var app = System.Windows.Application.Current;
        var menuStyle = (Style?)app.FindResource("RecordingContextMenuStyle");
        var itemStyle = (Style?)app.FindResource("RecordingContextMenuItem");
        var separatorStyle = (Style?)app.FindResource("RecordingContextMenuSeparator");

        var menu = new ContextMenu
        {
            Foreground = (System.Windows.Media.Brush)app.FindResource("TextBrush"),
        };

        if (menuStyle != null)
        {
            menu.Style = menuStyle;
        }

        var playItem = new MenuItem { Header = "Ph\u00E1t" };
        if (itemStyle != null)
        {
            playItem.Style = itemStyle;
        }
        playItem.Click += (_, _) => _viewModel.PlayFileCommand.Execute(recording);

        var renameItem = new MenuItem { Header = "\u0110\u1ED5i t\u00EAn" };
        if (itemStyle != null)
        {
            renameItem.Style = itemStyle;
        }
        renameItem.Click += (_, _) => _viewModel.RenameCommand.Execute(recording);

        var deleteItem = new MenuItem { Header = "X\u00F3a" };
        if (itemStyle != null)
        {
            deleteItem.Style = itemStyle;
        }
        deleteItem.Foreground = (System.Windows.Media.Brush)app.FindResource("Red");
        deleteItem.Click += (_, _) => _viewModel.DeleteCommand.Execute(recording);

        var separator = new Separator();
        if (separatorStyle != null)
        {
            separator.Style = separatorStyle;
        }

        menu.Items.Add(playItem);
        menu.Items.Add(renameItem);
        menu.Items.Add(separator);
        menu.Items.Add(deleteItem);

        item.ContextMenu = menu;
        menu.IsOpen = true;
        e.Handled = true;
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (_isExiting)
        {
            _systemTrayManager.Hide();
            base.OnClosing(e);
            return;
        }

        e.Cancel = true;
        Hide();
        _systemTrayManager.Show();
    }

    protected override void OnClosed(EventArgs e)
    {
        _systemTrayManager.Dispose();
        if (!_isExiting)
        {
            _viewModel.Dispose();
        }

        base.OnClosed(e);
    }

    public void SetExitingAndShutdown()
    {
        _isExiting = true;
        _viewModel.Dispose();
        _systemTrayManager.Hide();
        _systemTrayManager.Dispose();
        System.Windows.Application.Current.Shutdown();
    }
}




