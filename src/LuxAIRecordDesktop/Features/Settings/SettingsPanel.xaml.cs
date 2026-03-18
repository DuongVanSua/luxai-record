using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using LuxAI.Record.Desktop.Core.Models;
using LuxAI.Record.Desktop.Features.Dialogs;
using LuxAI.Record.Desktop.Infrastructure.Audio;
using LuxAI.Record.Desktop.Infrastructure.Backend;
using LuxAI.Record.Desktop.Infrastructure.System;

namespace LuxAI.Record.Desktop.Features.Settings;

public partial class SettingsPanel : global::System.Windows.Controls.UserControl
{
    public event Action<bool>? Closed;

    public SettingsPanel()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    public void LoadFromApp()
    {
        chkRunAtStartup.IsChecked = App.RunAtWindowsStartup;
        txtRecordingsDir.Text = App.RecordingsDir;
        txtPythonUrl.Text = App.PythonServiceUrl;
        chkAutoStartPython.IsChecked = App.AutoStartPython;
        txtPythonWorkingDir.Text = App.PythonWorkingDir ?? "";

        var devices = AudioInputDeviceResolver.GetAvailableDevices();
        var currentDeviceId = App.SelectedMicrophoneDeviceId;
        var currentDeviceName = App.SelectedMicrophoneDisplayName;
        var resolvedSelection = AudioInputDeviceResolver.ResolveConfiguredDevice(currentDeviceId, currentDeviceName);
        if (resolvedSelection == null && currentDeviceId != AudioInputDeviceResolver.DefaultDeviceId)
        {
            devices.Add(AudioInputDeviceResolver.CreateUnavailableDevice(currentDeviceId, currentDeviceName));
        }

        cboMic.ItemsSource = devices;
        foreach (AudioInputDeviceOption item in cboMic.Items)
        {
            if (resolvedSelection != null)
            {
                if (item.DeviceId == resolvedSelection.DeviceId
                    && string.Equals(item.DisplayName, resolvedSelection.DisplayName, StringComparison.Ordinal))
                {
                    cboMic.SelectedItem = item;
                    break;
                }
            }
            else if (item.DeviceId == currentDeviceId)
            {
                cboMic.SelectedItem = item;
                break;
            }
        }

        if (cboMic.SelectedItem == null && cboMic.Items.Count > 0)
        {
            cboMic.SelectedIndex = 0;
        }

        txtConnectionResult.Text = "";
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        LoadFromApp();
    }

    private void BtnBrowseRecordings_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new global::System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Ch\u1ECDn th\u01B0 m\u1EE5c l\u01B0u b\u1EA3n ghi \u00E2m",
            SelectedPath = Directory.Exists(txtRecordingsDir.Text) ? txtRecordingsDir.Text : "",
            UseDescriptionForTitle = true,
        };

        if (dialog.ShowDialog() == global::System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dialog.SelectedPath))
        {
            txtRecordingsDir.Text = dialog.SelectedPath;
        }
    }

    private void BtnBrowsePython_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new global::System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Ch\u1ECDn th\u01B0 m\u1EE5c voice backend (ch\u1EE9a server.py ho\u1EB7c start-voice-service.ps1)",
            SelectedPath = Directory.Exists(txtPythonWorkingDir.Text) ? txtPythonWorkingDir.Text : "",
            UseDescriptionForTitle = true,
        };

        if (dialog.ShowDialog() == global::System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dialog.SelectedPath))
        {
            txtPythonWorkingDir.Text = dialog.SelectedPath;
        }
    }

    private async void BtnTestConnection_Click(object sender, RoutedEventArgs e)
    {
        txtConnectionResult.Text = "\u0110ang ki\u1EC3m tra...";
        txtConnectionResult.Foreground = FindResource("TextDim") as global::System.Windows.Media.Brush;

        var baseUrl = txtPythonUrl.Text?.Trim();
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            baseUrl = "http://127.0.0.1:8765";
        }

        var client = new VoiceCommandApiClient(baseUrl);

        try
        {
            var isConnected = await client.HealthCheckAsync();
            if (!isConnected && chkAutoStartPython.IsChecked == true && !string.IsNullOrWhiteSpace(txtPythonWorkingDir.Text))
            {
                txtConnectionResult.Text = "\u0110ang kh\u1EDFi \u0111\u1ED9ng backend...";
                await VoiceBackendProcessManager.StartAsync(txtPythonWorkingDir.Text.Trim());
                await Task.Delay(6000);
                isConnected = await client.HealthCheckAsync();
            }

            txtConnectionResult.Text = isConnected
                ? "\u0110\u00E3 k\u1EBFt n\u1ED1i."
                : "Kh\u00F4ng k\u1EBFt n\u1ED1i \u0111\u01B0\u1EE3c.";
            txtConnectionResult.Foreground = isConnected
                ? FindResource("Green") as global::System.Windows.Media.Brush
                : FindResource("Red") as global::System.Windows.Media.Brush;
        }
        catch
        {
            txtConnectionResult.Text = "\u0110\u00E3 x\u1EA3y ra l\u1ED7i.";
            txtConnectionResult.Foreground = FindResource("Red") as global::System.Windows.Media.Brush;
        }
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        var serviceUrl = txtPythonUrl.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(serviceUrl) && !Uri.TryCreate(serviceUrl, UriKind.Absolute, out _))
        {
            AppMessageDialog.Show(
                Window.GetWindow(this),
                "LuxAI Record",
                "URL backend kh\u00F4ng h\u1EE3p l\u1EC7.",
                AppMessageDialogType.Warning);
            return;
        }

        App.RunAtWindowsStartup = chkRunAtStartup.IsChecked == true;
        WindowsStartupManager.SetRunAtWindowsStartup(App.RunAtWindowsStartup);

        if (!string.IsNullOrWhiteSpace(txtRecordingsDir.Text))
        {
            App.SetRecordingsDir(txtRecordingsDir.Text);
        }

        App.SetPythonServiceUrl(serviceUrl ?? "http://127.0.0.1:8765");
        App.AutoStartPython = chkAutoStartPython.IsChecked == true;
        App.PythonWorkingDir = string.IsNullOrWhiteSpace(txtPythonWorkingDir.Text)
            ? null
            : txtPythonWorkingDir.Text.Trim();

        if (cboMic.SelectedItem is AudioInputDeviceOption microphone)
        {
            App.SetSelectedMicrophone(microphone);
        }

        Closed?.Invoke(true);
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        Closed?.Invoke(false);
    }
}
