using System.Diagnostics;
using System.IO;

namespace LuxAI.Record.Desktop.Infrastructure.Backend;

public static class VoiceBackendProcessManager
{
    private static readonly string[] ScriptLauncherCandidates = ["start-voice-service.ps1", "run.ps1"];
    private static readonly string[] PythonEntryPointCandidates = ["server.py", "app.py"];
    private static readonly string[] ExecutableCandidates = ["LuxAIRecordVoiceService.exe", "LuxAI.Record.VoiceService.exe", "LuxAI.Python.exe"];

    private static Process? _process;

    public static async Task StartAsync(string? workingDirectoryOverride = null, CancellationToken cancellationToken = default)
    {
        var workingDirectory = !string.IsNullOrWhiteSpace(workingDirectoryOverride)
            ? workingDirectoryOverride
            : App.PythonWorkingDir;

        if (string.IsNullOrWhiteSpace(workingDirectory) || !Directory.Exists(workingDirectory))
        {
            return;
        }

        var launcherScript = ResolveExistingFile(workingDirectory, ScriptLauncherCandidates);
        var pythonEntryPoint = ResolveExistingFile(workingDirectory, PythonEntryPointCandidates);
        var packagedExecutable = ResolveExistingFile(workingDirectory, ExecutableCandidates);

        string? fileName = null;
        string? arguments = null;
        if (packagedExecutable != null)
        {
            fileName = packagedExecutable;
            arguments = "";
        }
        else if (launcherScript != null)
        {
            fileName = "pwsh";
            arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{launcherScript}\"";
        }
        else if (pythonEntryPoint != null)
        {
            fileName = "python";
            arguments = Path.GetFileName(pythonEntryPoint);
        }

        if (fileName == null)
        {
            return;
        }

        try
        {
            _process?.Kill(true);
        }
        catch
        {
        }

        _process = null;

        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments ?? "",
            WorkingDirectory = workingDirectory,
            CreateNoWindow = true,
            UseShellExecute = false,
        };

        try
        {
            _process = Process.Start(startInfo);
            if (_process != null)
            {
                await Task.Delay(4000, cancellationToken).ConfigureAwait(false);
            }
        }
        catch
        {
            _process = null;
            if (fileName == "pwsh" && !string.IsNullOrEmpty(arguments))
            {
                try
                {
                    startInfo.FileName = "powershell";
                    _process = Process.Start(startInfo);
                    if (_process != null)
                    {
                        await Task.Delay(4000, cancellationToken).ConfigureAwait(false);
                    }
                }
                catch
                {
                    _process = null;
                }
            }
        }
    }

    public static void Stop()
    {
        try
        {
            if (_process != null && !_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
            }
        }
        catch
        {
        }
        finally
        {
            _process = null;
        }
    }

    private static string? ResolveExistingFile(string directory, IEnumerable<string> candidateNames)
    {
        foreach (var candidateName in candidateNames)
        {
            var candidatePath = Path.Combine(directory, candidateName);
            if (File.Exists(candidatePath))
            {
                return candidatePath;
            }
        }

        return null;
    }
}

