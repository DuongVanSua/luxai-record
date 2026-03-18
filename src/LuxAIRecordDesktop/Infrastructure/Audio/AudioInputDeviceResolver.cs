using LuxAI.Record.Desktop.Core.Models;
using NAudio.Wave;

namespace LuxAI.Record.Desktop.Infrastructure.Audio;

public static class AudioInputDeviceResolver
{
    public const int DefaultDeviceId = -1;
    private const string DefaultDeviceDisplayName = "M\u1EB7c \u0111\u1ECBnh (thi\u1EBFt b\u1ECB m\u1EB7c \u0111\u1ECBnh c\u1EE7a Windows)";

    public static List<AudioInputDeviceOption> GetAvailableDevices()
    {
        var devices = new List<AudioInputDeviceOption>
        {
            new()
            {
                DeviceId = DefaultDeviceId,
                DisplayName = DefaultDeviceDisplayName,
                IsDefaultDevice = true,
            },
        };

        for (var i = 0; i < WaveIn.DeviceCount; i++)
        {
            var capabilities = WaveIn.GetCapabilities(i);
            devices.Add(new AudioInputDeviceOption
            {
                DeviceId = i,
                DisplayName = capabilities.ProductName.Trim(),
            });
        }

        return devices;
    }

    public static AudioInputDeviceOption? ResolveConfiguredDevice(int persistedDeviceId, string? persistedDeviceName)
    {
        var devices = GetAvailableDevices();
        if (persistedDeviceId == DefaultDeviceId)
        {
            return devices.FirstOrDefault(device => device.IsDefaultDevice);
        }

        var normalizedPersistedName = NormalizeName(persistedDeviceName);
        var explicitDevices = devices.Where(device => !device.IsDefaultDevice).ToList();

        if (persistedDeviceId >= 0 && persistedDeviceId < WaveIn.DeviceCount)
        {
            var indexedDevice = explicitDevices.FirstOrDefault(device => device.DeviceId == persistedDeviceId);
            if (indexedDevice != null)
            {
                if (string.IsNullOrWhiteSpace(normalizedPersistedName)
                    || NormalizeName(indexedDevice.DisplayName) == normalizedPersistedName)
                {
                    return indexedDevice;
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(normalizedPersistedName))
        {
            var matches = explicitDevices
                .Where(device => NormalizeName(device.DisplayName) == normalizedPersistedName)
                .ToList();

            if (matches.Count == 1)
            {
                return matches[0];
            }

            if (matches.Count > 1)
            {
                return matches.FirstOrDefault(device => device.DeviceId == persistedDeviceId);
            }
        }

        return null;
    }

    public static AudioInputDeviceOption CreateUnavailableDevice(int deviceId, string? displayName)
    {
        var fallbackName = string.IsNullOrWhiteSpace(displayName)
            ? "Microphone \u0111\u00e3 ch\u1ecdn"
            : displayName.Trim();

        return new AudioInputDeviceOption
        {
            DeviceId = deviceId,
            DisplayName = $"{fallbackName} (kh\u00f4ng kh\u1ea3 d\u1ee5ng)",
            IsUnavailable = true,
        };
    }

    public static string GetConfiguredDeviceUnavailableMessage(string? deviceName)
    {
        var deviceLabel = string.IsNullOrWhiteSpace(deviceName)
            ? "microphone \u0111\u00e3 ch\u1ecdn"
            : $"\"{deviceName.Trim()}\"";

        return $"Kh\u00f4ng th\u1ec3 kh\u1edfi t\u1ea1o {deviceLabel}. App s\u1ebd kh\u00f4ng fallback sang microphone m\u1eb7c \u0111\u1ecbnh. H\u00e3y m\u1edf C\u00e0i \u0111\u1eb7t v\u00e0 ch\u1ecdn l\u1ea1i thi\u1ebft b\u1ecb.";
    }

    private static string NormalizeName(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToUpperInvariant();
    }
}
