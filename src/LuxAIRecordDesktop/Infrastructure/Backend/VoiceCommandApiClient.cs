using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LuxAI.Record.Desktop.Infrastructure.Backend;

public class VoiceCommandApiClient
{
    private const int CommandTimeoutSeconds = 25;
    private const int HealthTimeoutSeconds = 5;

    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    public VoiceCommandApiClient(string? baseUrl = null)
    {
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(baseUrl ?? "http://127.0.0.1:8765"),
            Timeout = TimeSpan.FromSeconds(30),
        };
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        _jsonSerializerOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
    }

    public async Task<CommandDecisionResponse?> SendCommandUtteranceAsync(byte[] pcm16KhzMono, string appState, bool isPlaying, CancellationToken cancellationToken = default)
    {
        if (pcm16KhzMono == null || pcm16KhzMono.Length == 0)
        {
            return null;
        }

        var wavPayload = BuildWavFromPcm16KhzMono(pcm16KhzMono);
        return await SendVoiceCommandAsync(wavPayload, "audio.wav", appState, isPlaying, cancellationToken).ConfigureAwait(false);
    }

    public async Task<CommandDecisionResponse?> SendVoiceCommandAsync(byte[] audioBytes, string fileName, string appState, bool isPlaying, CancellationToken cancellationToken = default)
    {
        const int maxRetries = 2;
        const int retryDelayMilliseconds = 1000;

        for (var attempt = 0; attempt <= maxRetries; attempt++)
        {
            try
            {
                using var requestCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                requestCancellation.CancelAfter(TimeSpan.FromSeconds(CommandTimeoutSeconds));

                using var form = new MultipartFormDataContent();
                using var fileContent = new ByteArrayContent(audioBytes);
                fileContent.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
                form.Add(fileContent, "audio", fileName);
                form.Add(new StringContent(string.IsNullOrWhiteSpace(appState) ? "idle" : appState), "app_state");
                form.Add(new StringContent(isPlaying ? "true" : "false"), "is_playing");
                form.Add(new StringContent("true"), "command_mode");

                var response = await _httpClient.PostAsync("/api/voice/command", form, requestCancellation.Token).ConfigureAwait(false);
                if (response.StatusCode == global::System.Net.HttpStatusCode.ServiceUnavailable)
                {
                    return new CommandDecisionResponse
                    {
                        Transcript = "",
                        Command = "UNKNOWN",
                        Execute = false,
                        RejectReason = "backend_unavailable",
                    };
                }

                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                return await response.Content.ReadFromJsonAsync<CommandDecisionResponse>(_jsonSerializerOptions, requestCancellation.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return null;
            }
            catch (Exception) when (attempt < maxRetries)
            {
                await Task.Delay(retryDelayMilliseconds, cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                return null;
            }
        }

        return null;
    }

    public async Task<bool> HealthCheckAsync(CancellationToken cancellationToken = default)
    {
        const int maxRetries = 3;
        const int retryDelayMilliseconds = 1500;

        for (var attempt = 0; attempt <= maxRetries; attempt++)
        {
            try
            {
                using var requestCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                requestCancellation.CancelAfter(TimeSpan.FromSeconds(HealthTimeoutSeconds));
                var response = await _httpClient.GetAsync("/health", requestCancellation.Token).ConfigureAwait(false);
                if (response.IsSuccessStatusCode)
                {
                    return true;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return false;
            }
            catch
            {
            }

            if (attempt < maxRetries)
            {
                await Task.Delay(retryDelayMilliseconds, cancellationToken).ConfigureAwait(false);
            }
        }

        return false;
    }

    private static byte[] BuildWavFromPcm16KhzMono(byte[] pcm)
    {
        const int sampleRate = 16000;
        const int channels = 1;
        const int bitsPerSample = 16;
        var dataSize = pcm.Length;
        var blockAlign = channels * (bitsPerSample / 8);
        var byteRate = sampleRate * blockAlign;

        using var stream = new MemoryStream(44 + dataSize);
        using var writer = new BinaryWriter(stream);
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + dataSize);
        writer.Write(Encoding.ASCII.GetBytes("WAVE"));
        writer.Write(Encoding.ASCII.GetBytes("fmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)channels);
        writer.Write(sampleRate);
        writer.Write(byteRate);
        writer.Write((short)blockAlign);
        writer.Write((short)bitsPerSample);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(dataSize);
        writer.Write(pcm);
        return stream.ToArray();
    }
}

public class CommandDecisionResponse
{
    [JsonPropertyName("success")] public bool Success { get; set; }
    [JsonPropertyName("transcript")] public string Transcript { get; set; } = "";
    [JsonPropertyName("normalized_text")] public string NormalizedText { get; set; } = "";
    [JsonPropertyName("command")] public string Command { get; set; } = "UNKNOWN";
    [JsonPropertyName("language")] public string Language { get; set; } = "vi";
    [JsonPropertyName("stt_confidence")] public double SttConfidence { get; set; }
    [JsonPropertyName("match_score")] public double MatchScore { get; set; }
    [JsonPropertyName("final_score")] public double FinalScore { get; set; }
    [JsonPropertyName("ambiguous")] public bool Ambiguous { get; set; }
    [JsonPropertyName("allowed_by_state")] public bool AllowedByState { get; set; }
    [JsonPropertyName("execute")] public bool Execute { get; set; }
    [JsonPropertyName("reject_reason")] public string RejectReason { get; set; } = "";
}

