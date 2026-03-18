using Microsoft.Win32;

namespace LuxAI.Record.Desktop.Infrastructure.System;

public static class WindowsStartupManager
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "LuxAI Record";
    private const string LegacyValueName = "LuxAI";

    public static void SetRunAtWindowsStartup(bool enable)
    {
        try
        {
            var executablePath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(executablePath))
            {
                return;
            }

            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            if (key == null)
            {
                return;
            }

            if (enable)
            {
                key.DeleteValue(LegacyValueName, throwOnMissingValue: false);
                key.SetValue(ValueName, $"\"{executablePath}\"");
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
                key.DeleteValue(LegacyValueName, throwOnMissingValue: false);
            }
        }
        catch
        {
        }
    }

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            var currentValue = key?.GetValue(ValueName)?.ToString();
            var legacyValue = key?.GetValue(LegacyValueName)?.ToString();
            return !string.IsNullOrEmpty(currentValue) || !string.IsNullOrEmpty(legacyValue);
        }
        catch
        {
            return false;
        }
    }
}
