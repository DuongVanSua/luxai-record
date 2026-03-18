using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using LuxAI.Record.Desktop.Features.Dialogs;
using LuxAI.Record.Desktop.Core.Models;
using LuxAI.Record.Desktop.Infrastructure.Audio;
using Microsoft.Extensions.Configuration;

namespace LuxAI.Record.Desktop;

public partial class App : System.Windows.Application
{
    private const string AppDisplayName = "LuxAI Record";
    private const string LocalSettingsFolderName = "LuxAI Record";
    private const string DefaultPythonServiceUrl = "http://127.0.0.1:8765";

    private static readonly string[] ConfigSectionNames = ["LuxAIRecord", "LuxAI"];
    private static readonly string[] PackagedBackendDirectories = ["Python", "LuxAIRecordVoiceService", "LuxAI.Record.VoiceService", "LuxAI.Python"];
    private static readonly string[] DevelopmentBackendDirectories = ["LuxAIRecordVoiceService", "LuxAI.Record.VoiceService", "LuxAI.Python"];
    private static readonly string[] BackendExecutableNames = ["LuxAIRecordVoiceService.exe", "LuxAI.Record.VoiceService.exe", "LuxAI.Python.exe"];
    private static readonly string[] BackendLauncherScripts = ["start-voice-service.ps1", "run.ps1"];
    private static readonly string[] BackendEntryPoints = ["server.py", "app.py"];

    private static readonly object UserSettingsLock = new();
    private static UserSettingsFile? _userSettings;

    public static IConfiguration Configuration { get; private set; } = null!;

    private static string UserSettingsPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), LocalSettingsFolderName, "user_settings.json");

    private static string DefaultRecordingsDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), LocalSettingsFolderName, "Recordings");

    public static string PythonServiceUrl
    {
        get
        {
            LoadUserSettingsIfNeeded();
            var persistedUrl = _userSettings?.PythonServiceUrl;
            if (!string.IsNullOrWhiteSpace(persistedUrl))
            {
                return persistedUrl;
            }

            return GetConfiguredValue("PythonServiceUrl") ?? DefaultPythonServiceUrl;
        }
    }

    public static string RecordingsDir
    {
        get
        {
            LoadUserSettingsIfNeeded();
            var persistedPath = _userSettings?.RecordingsDir;
            if (!string.IsNullOrWhiteSpace(persistedPath))
            {
                return persistedPath;
            }

            return GetConfiguredValue("RecordingsDir") ?? DefaultRecordingsDirectory;
        }
    }

    public static bool AutoStartPython
    {
        get
        {
            LoadUserSettingsIfNeeded();
            return _userSettings?.AutoStartPython ?? false;
        }
        set
        {
            LoadUserSettingsIfNeeded();
            if (_userSettings != null)
            {
                _userSettings.AutoStartPython = value;
                SaveUserSettings();
            }
        }
    }

    public static string? PythonWorkingDir
    {
        get
        {
            LoadUserSettingsIfNeeded();
            var persistedPath = _userSettings?.PythonWorkingDir;
            if (!string.IsNullOrWhiteSpace(persistedPath) && Directory.Exists(persistedPath))
            {
                return persistedPath.Trim();
            }

            return GetDefaultPythonWorkingDir();
        }
        set
        {
            LoadUserSettingsIfNeeded();
            if (_userSettings != null)
            {
                _userSettings.PythonWorkingDir = value ?? "";
                SaveUserSettings();
            }
        }
    }

    public static int SelectedMicrophoneDeviceId
    {
        get
        {
            LoadUserSettingsIfNeeded();
            return _userSettings?.SelectedMicrophoneDeviceId ?? -1;
        }
        set
        {
            LoadUserSettingsIfNeeded();
            if (_userSettings != null)
            {
                _userSettings.SelectedMicrophoneDeviceId = value;
                if (value == AudioInputDeviceResolver.DefaultDeviceId)
                {
                    _userSettings.SelectedMicrophoneDisplayName = null;
                }
                SaveUserSettings();
            }
        }
    }

    public static string? SelectedMicrophoneDisplayName
    {
        get
        {
            LoadUserSettingsIfNeeded();
            return string.IsNullOrWhiteSpace(_userSettings?.SelectedMicrophoneDisplayName)
                ? null
                : _userSettings!.SelectedMicrophoneDisplayName!.Trim();
        }
        set
        {
            LoadUserSettingsIfNeeded();
            if (_userSettings != null)
            {
                _userSettings.SelectedMicrophoneDisplayName = string.IsNullOrWhiteSpace(value)
                    ? null
                    : value.Trim();
                SaveUserSettings();
            }
        }
    }

    public static void SetSelectedMicrophone(AudioInputDeviceOption microphone)
    {
        LoadUserSettingsIfNeeded();
        if (_userSettings == null)
        {
            return;
        }

        _userSettings.SelectedMicrophoneDeviceId = microphone.DeviceId;
        _userSettings.SelectedMicrophoneDisplayName = microphone.IsDefaultDevice || microphone.DeviceId == AudioInputDeviceResolver.DefaultDeviceId
            ? null
            : microphone.DisplayName.Trim();
        SaveUserSettings();
    }

    public static bool RunAtWindowsStartup
    {
        get
        {
            LoadUserSettingsIfNeeded();
            return _userSettings?.RunAtWindowsStartup ?? false;
        }
        set
        {
            LoadUserSettingsIfNeeded();
            if (_userSettings != null)
            {
                _userSettings.RunAtWindowsStartup = value;
                SaveUserSettings();
            }
        }
    }

    public static bool MinimizeToTrayOnStartup
    {
        get
        {
            LoadUserSettingsIfNeeded();
            return _userSettings?.MinimizeToTrayOnStartup ?? false;
        }
        set
        {
            LoadUserSettingsIfNeeded();
            if (_userSettings != null)
            {
                _userSettings.MinimizeToTrayOnStartup = value;
                SaveUserSettings();
            }
        }
    }

    public static void SetRecordingsDir(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(fullPath);
        LoadUserSettingsIfNeeded();
        if (_userSettings != null)
        {
            _userSettings.RecordingsDir = fullPath;
            SaveUserSettings();
        }
    }

    public static void SetPythonServiceUrl(string url)
    {
        LoadUserSettingsIfNeeded();
        if (_userSettings != null)
        {
            _userSettings.PythonServiceUrl = string.IsNullOrWhiteSpace(url) ? DefaultPythonServiceUrl : url.Trim();
            SaveUserSettings();
        }
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            AppMessageDialog.Show(
                owner: null,
                title: $"{AppDisplayName} - \u004c\u1ed7i",
                message: $"L\u1ed7i: {args.Exception.Message}\n\n{args.Exception.StackTrace}",
                type: AppMessageDialogType.Error);
            args.Handled = true;
        };

        try
        {
            Configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
                .Build();
        }
        catch (Exception ex)
        {
            AppMessageDialog.Show(null, AppDisplayName, $"Kh\u00f4ng \u0111\u1ecdc \u0111\u01b0\u1ee3c c\u1ea5u h\u00ecnh: {ex.Message}", AppMessageDialogType.Warning);
        }
    }

    private static void LoadUserSettingsIfNeeded()
    {
        lock (UserSettingsLock)
        {
            if (_userSettings != null)
            {
                return;
            }

            try
            {
                if (File.Exists(UserSettingsPath))
                {
                    var json = File.ReadAllText(UserSettingsPath);
                    _userSettings = JsonSerializer.Deserialize<UserSettingsFile>(json) ?? new UserSettingsFile();
                }
                else
                {
                    _userSettings = new UserSettingsFile();
                }
            }
            catch
            {
                _userSettings = new UserSettingsFile();
            }
        }
    }

    private static void SaveUserSettings()
    {
        LoadUserSettingsIfNeeded();
        var settingsDirectory = Path.GetDirectoryName(UserSettingsPath);
        if (!string.IsNullOrEmpty(settingsDirectory))
        {
            Directory.CreateDirectory(settingsDirectory);
        }

        try
        {
            var json = JsonSerializer.Serialize(_userSettings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(UserSettingsPath, json);
        }
        catch
        {
        }
    }

    private static string? GetConfiguredValue(string key)
    {
        foreach (var sectionName in ConfigSectionNames)
        {
            var value = Configuration?[$"{sectionName}:{key}"];
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }

    private static string? GetDefaultPythonWorkingDir()
    {
        var baseDirectory = AppContext.BaseDirectory;
        if (string.IsNullOrWhiteSpace(baseDirectory))
        {
            return null;
        }

        var candidates = new List<string>();
        candidates.AddRange(PackagedBackendDirectories.Select(directoryName => Path.Combine(baseDirectory, directoryName)));

        var currentDirectory = Path.GetDirectoryName(baseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        if (!string.IsNullOrEmpty(currentDirectory))
        {
            foreach (var directoryName in DevelopmentBackendDirectories)
            {
                candidates.Add(Path.Combine(currentDirectory, directoryName));
            }

            for (var depth = 0; depth < 5 && !string.IsNullOrEmpty(currentDirectory); depth++)
            {
                currentDirectory = Path.GetDirectoryName(currentDirectory);
                if (string.IsNullOrEmpty(currentDirectory))
                {
                    break;
                }

                foreach (var directoryName in DevelopmentBackendDirectories)
                {
                    candidates.Add(Path.Combine(currentDirectory, directoryName));
                    candidates.Add(Path.Combine(currentDirectory, "src", directoryName));
                }
            }
        }

        foreach (var candidate in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!Directory.Exists(candidate))
            {
                continue;
            }

            if (BackendExecutableNames.Any(fileName => File.Exists(Path.Combine(candidate, fileName)))
                || BackendLauncherScripts.Any(fileName => File.Exists(Path.Combine(candidate, fileName)))
                || BackendEntryPoints.Any(fileName => File.Exists(Path.Combine(candidate, fileName))))
            {
                return candidate;
            }
        }

        return null;
    }

    private sealed class UserSettingsFile
    {
        [JsonPropertyName("RecordingsDir")]
        public string? RecordingsDir { get; set; }

        [JsonPropertyName("PythonServiceUrl")]
        public string? PythonServiceUrl { get; set; }

        [JsonPropertyName("AutoStartPython")]
        public bool AutoStartPython { get; set; }

        [JsonPropertyName("PythonWorkingDir")]
        public string? PythonWorkingDir { get; set; }

        [JsonPropertyName("SelectedMicrophoneDeviceId")]
        public int SelectedMicrophoneDeviceId { get; set; } = -1;

        [JsonPropertyName("SelectedMicrophoneDisplayName")]
        public string? SelectedMicrophoneDisplayName { get; set; }

        [JsonPropertyName("RunAtWindowsStartup")]
        public bool RunAtWindowsStartup { get; set; }

        [JsonPropertyName("MinimizeToTrayOnStartup")]
        public bool MinimizeToTrayOnStartup { get; set; }
    }
}


