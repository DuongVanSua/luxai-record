using System.IO;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace LuxAI.Record.Desktop.Infrastructure.Audio;

public class AudioCaptureService : IDisposable
{
    public const int TargetSampleRate = 16000;
    public const int RawSampleRate = 44100;
    private const int CaptureRate = 44100;
    private const int BitsPerSample = 16;
    private const int Channels = 1;

    private WaveInEvent? _waveIn;
    private readonly List<byte> _buffer = new();
    private int _chunkStartIndex;
    private int _maxBufferBytes;

    /// <summary>2s t\u1ea1i 44.1kHz mono 16bit - d\u00f9ng cho listen (sliding window). Record d\u00f9ng max l\u1edbn h\u01a1n.</summary>
    private const int DefaultListenBufferBytes = 44100 * 2 * 2;

    public bool IsRecording => _waveIn != null;

    public int ActiveDeviceNumber { get; private set; } = AudioInputDeviceResolver.DefaultDeviceId;

    public string? ActiveDeviceName { get; private set; }

    /// <param name="deviceNumber">Device number from NAudio (0-based). Use -1 for the Windows default device.</param>
    /// <param name="deviceDisplayName">Persisted device display name used to verify that the requested device is still the same physical source.</param>
    /// <param name="maxBufferDurationMs">0 = gi\u1eef full b\u1ea3n thu (t\u1ed1i \u0111a 10 ph\u00fat). 2000 = ch\u1ec9 gi\u1eef 2s (cho listen keyword).</param>
    public void Start(int deviceNumber = AudioInputDeviceResolver.DefaultDeviceId, string? deviceDisplayName = null, int maxBufferDurationMs = 2000)
    {
        Stop();

        _buffer.Clear();
        _chunkStartIndex = 0;
        _maxBufferBytes = maxBufferDurationMs <= 0
            ? CaptureRate * (BitsPerSample / 8) * Channels * 600
            : (int)((long)CaptureRate * (BitsPerSample / 8) * Channels * maxBufferDurationMs / 1000);

        int deviceCount = WaveIn.DeviceCount;
        if (deviceCount <= 0)
            throw new InvalidOperationException("Kh\u00f4ng t\u00ecm th\u1ea5y thi\u1ebft b\u1ecb microphone.");

        var resolvedDevice = AudioInputDeviceResolver.ResolveConfiguredDevice(deviceNumber, deviceDisplayName);
        if (resolvedDevice == null)
            throw new InvalidOperationException(AudioInputDeviceResolver.GetConfiguredDeviceUnavailableMessage(deviceDisplayName));

        _waveIn = new WaveInEvent
        {
            DeviceNumber = resolvedDevice.DeviceId,
            WaveFormat = new WaveFormat(CaptureRate, BitsPerSample, Channels),
            BufferMilliseconds = 100
        };
        _waveIn.DataAvailable += (_, e) =>
        {
            var bytes = new byte[e.BytesRecorded];
            Array.Copy(e.Buffer!, bytes, e.BytesRecorded);
            lock (_buffer)
            {
                _buffer.AddRange(bytes);
                if (_buffer.Count > _maxBufferBytes)
                {
                    int removeCount = _buffer.Count - _maxBufferBytes;
                    _buffer.RemoveRange(0, removeCount);
                    _chunkStartIndex = Math.Max(0, _chunkStartIndex - removeCount);
                }
            }
        };

        ActiveDeviceNumber = resolvedDevice.DeviceId;
        ActiveDeviceName = resolvedDevice.DisplayName;
        _waveIn.StartRecording();
    }

    public void Stop()
    {
        _waveIn?.StopRecording();
        _waveIn?.Dispose();
        _waveIn = null;
        ActiveDeviceNumber = AudioInputDeviceResolver.DefaultDeviceId;
        ActiveDeviceName = null;
    }

    public byte[] GetLatestChunk16k()
    {
        byte[] chunk;
        lock (_buffer)
        {
            if (_chunkStartIndex >= _buffer.Count)
                return Array.Empty<byte>();
            int len = _buffer.Count - _chunkStartIndex;
            chunk = new byte[len];
            _buffer.CopyTo(_chunkStartIndex, chunk, 0, len);
            _chunkStartIndex = _buffer.Count;
        }
        if (chunk.Length == 0) return chunk;
        return ResampleTo16k(chunk);
    }

    /// <summary>
    /// Láº¥y N ms Ã¢m thanh gáº§n nháº¥t (sliding window), khÃ´ng tiÃªu thá»¥ buffer.
    /// DÃ¹ng cho listen keyword: gá»­i 1.2â€“1.5s gáº§n nháº¥t má»—i láº§n Ä‘á»ƒ "báº¯t Ä‘áº§u"/"káº¿t thÃºc" náº±m trá»n trong má»™t chunk.
    /// </summary>
    public byte[] GetLastDurationChunk16k(int durationMs)
    {
        if (durationMs <= 0) return Array.Empty<byte>();
        int bytesAt44k = (int)((long)CaptureRate * (BitsPerSample / 8) * Channels * durationMs / 1000);
        byte[] chunk;
        lock (_buffer)
        {
            if (_buffer.Count == 0) return Array.Empty<byte>();
            int take = Math.Min(bytesAt44k, _buffer.Count);
            int start = _buffer.Count - take;
            chunk = new byte[take];
            _buffer.CopyTo(start, chunk, 0, take);
        }
        if (chunk.Length == 0) return chunk;
        return ResampleTo16k(chunk);
    }

    /// <summary>Thá»i lÆ°á»£ng buffer hiá»‡n táº¡i (ms).</summary>
    public int GetBufferDurationMs()
    {
        lock (_buffer)
        {
            int bytesPerMs = CaptureRate * (BitsPerSample / 8) * Channels / 1000;
            if (bytesPerMs <= 0) return 0;
            return _buffer.Count / bytesPerMs;
        }
    }

    public byte[] GetRawBufferTrimmed(int trimMs)
    {
        lock (_buffer)
        {
            int bytesPerMs = CaptureRate * (BitsPerSample / 8) * Channels / 1000;
            int trimBytes = trimMs * bytesPerMs;
            int keepBytes = Math.Max(0, _buffer.Count - trimBytes);
            if (keepBytes <= 0) return Array.Empty<byte>();
            var result = new byte[keepBytes];
            _buffer.CopyTo(0, result, 0, keepBytes);
            return result;
        }
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    //  Audio Processing Pipeline
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    /// <summary>
    /// Full processing: HighPass â†’ Spectral Noise Reduction â†’ NoiseGate â†’ Normalize â†’ SoftLimit.
    /// DÃ¹ng cho chunk gá»­i STT (listen), khÃ´ng dÃ¹ng cho lÆ°u báº£n thu.
    /// </summary>
    public static byte[] ProcessAudio(byte[] pcm16, int sampleRate)
    {
        var samples = PcmToSamples(pcm16);
        if (samples.Length == 0) return pcm16;

        HighPassFilter(samples, sampleRate, cutoffHz: 100.0);
        ReduceNoiseSpectral(samples, sampleRate); // Khá»­ táº¡p Ã¢m trong miá»n táº§n sá»‘
        NoiseGate(samples, sampleRate, attackMs: 5, releaseMs: 80);
        Normalize(samples, targetDb: -1.0);
        SoftLimit(samples);

        return SamplesToPcm(samples);
    }

    /// <summary>
    /// Chá»‰ chuáº©n hÃ³a má»©c + soft limit khi lÆ°u báº£n thu. KhÃ´ng khá»­ á»“n / noise gate Ä‘á»ƒ giá»¯ Ã¢m lÆ°á»£ng vÃ  cháº¥t lÆ°á»£ng (nháº¡c, giá»ng nÃ³i).
    /// </summary>
    public static byte[] ProcessAudioForRecording(byte[] pcm16, int sampleRate)
    {
        var samples = PcmToSamples(pcm16);
        if (samples.Length == 0) return pcm16;
        Normalize(samples, targetDb: -1.0);
        SoftLimit(samples);
        return SamplesToPcm(samples);
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    //  Spectral subtraction â€” khá»­ táº¡p Ã¢m (á»“n ná»n khi Ä‘ang nÃ³i)
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    private const int FftSize = 1024;
    private const int HopSize = 512; // 50% overlap
    private const double NoiseOverSubtract = 2.5; // Trá»« máº¡nh Æ°á»›c lÆ°á»£ng nhiá»…u â†’ giáº£m táº¡p Ã¢m rÃµ
    private const double SpectralFloor = 0.001;  // SÃ n phá»• nhá» â†’ Ã­t "musical noise"

    /// <summary>
    /// Khá»­ táº¡p Ã¢m báº±ng spectral subtraction: Æ°á»›c lÆ°á»£ng phá»• nhiá»…u tá»« ~400ms Ä‘áº§u,
    /// rá»“i trá»« khá»i tá»«ng khung FFT (giá»¯ phase, chá»‰ giáº£m magnitude).
    /// </summary>
    public static void ReduceNoiseSpectral(double[] samples, int sampleRate)
    {
        int numSamples = samples.Length;
        if (numSamples < FftSize * 2) return;

        // Sá»‘ khung dÃ¹ng Ä‘á»ƒ Æ°á»›c lÆ°á»£ng nhiá»…u (~400ms Ä‘áº§u)
        int noiseFrames = Math.Min((sampleRate * 400 / 1000 - FftSize) / HopSize + 1, 32);
        if (noiseFrames < 2) return;

        double[] window = HannWindow(FftSize);
        double[] noiseMag = new double[FftSize / 2 + 1];

        // Æ¯á»›c lÆ°á»£ng phá»• nhiá»…u: trung bÃ¬nh magnitude cá»§a cÃ¡c khung Ä‘áº§u
        for (int f = 0; f < noiseFrames; f++)
        {
            int start = f * HopSize;
            if (start + FftSize > numSamples) break;
            var re = new double[FftSize];
            var im = new double[FftSize];
            for (int i = 0; i < FftSize; i++)
                re[i] = samples[start + i] * window[i];
            Fft(re, im, inverse: false);
            for (int k = 0; k <= FftSize / 2; k++)
            {
                double mag = Math.Sqrt(re[k] * re[k] + im[k] * im[k]);
                noiseMag[k] += mag;
            }
        }
        for (int k = 0; k <= FftSize / 2; k++)
            noiseMag[k] = (noiseMag[k] / noiseFrames) * NoiseOverSubtract;

        // Output overlap-add buffer
        double[] outBuf = new double[numSamples];
        double[] windowSq = new double[FftSize];
        for (int i = 0; i < FftSize; i++)
            windowSq[i] = window[i] * window[i];

        int frameCount = (numSamples - FftSize) / HopSize + 1;
        for (int f = 0; f < frameCount; f++)
        {
            int start = f * HopSize;
            var re = new double[FftSize];
            var im = new double[FftSize];
            for (int i = 0; i < FftSize; i++)
                re[i] = samples[start + i] * window[i];
            Fft(re, im, inverse: false);

            for (int k = 0; k <= FftSize / 2; k++)
            {
                double mag = Math.Sqrt(re[k] * re[k] + im[k] * im[k]);
                double magNew = Math.Max(mag - noiseMag[k], SpectralFloor);
                double scale = mag > 1e-10 ? magNew / mag : 0;
                re[k] *= scale;
                im[k] *= scale;
                if (k > 0 && k < FftSize / 2)
                {
                    int k2 = FftSize - k;
                    re[k2] *= scale;
                    im[k2] *= scale;
                }
            }
            Fft(re, im, inverse: true);
            for (int i = 0; i < FftSize; i++)
            {
                if (start + i < numSamples)
                    outBuf[start + i] += re[i] * window[i] / FftSize; // overlap-add, Hann 50% â†’ tá»•ng = 1
            }
        }

        for (int i = 0; i < numSamples; i++)
            samples[i] = outBuf[i];
    }

    private static double[] HannWindow(int n)
    {
        var w = new double[n];
        for (int i = 0; i < n; i++)
            w[i] = 0.5 * (1.0 - Math.Cos(2.0 * Math.PI * i / n));
        return w;
    }

    /// <summary>In-place radix-2 FFT (complex). Length must be power of 2.</summary>
    private static void Fft(double[] re, double[] im, bool inverse)
    {
        int n = re.Length;
        double sign = inverse ? 1.0 : -1.0;
        int j = 0;
        for (int i = 0; i < n - 1; i++)
        {
            if (i < j)
            {
                (re[i], re[j]) = (re[j], re[i]);
                (im[i], im[j]) = (im[j], im[i]);
            }
            int k = n >> 1;
            while (j >= k) { j -= k; k >>= 1; }
            j += k;
        }
        for (int len = 2; len <= n; len <<= 1)
        {
            double angle = sign * 2.0 * Math.PI / len;
            double wlenRe = Math.Cos(angle);
            double wlenIm = Math.Sin(angle);
            for (int i = 0; i < n; i += len)
            {
                double wRe = 1, wIm = 0;
                for (int j0 = 0; j0 < len / 2; j0++)
                {
                    int u = i + j0;
                    int t = u + len / 2;
                    double tRe = re[t] * wRe - im[t] * wIm;
                    double tIm = re[t] * wIm + im[t] * wRe;
                    re[t] = re[u] - tRe;
                    im[t] = im[u] - tIm;
                    re[u] += tRe;
                    im[u] += tIm;
                    double nextWRe = wlenRe * wRe - wlenIm * wIm;
                    wIm = wlenRe * wIm + wlenIm * wRe;
                    wRe = nextWRe;
                }
            }
        }
    }

    /// <summary>
    /// Biquad high-pass filter â€” loáº¡i bá» tiáº¿ng Ã¹ Ä‘iá»‡n (50/60Hz),
    /// tiáº¿ng quáº¡t, rung bÃ n, low rumble.
    /// </summary>
    public static void HighPassFilter(double[] samples, int sampleRate, double cutoffHz)
    {
        double w0 = 2.0 * Math.PI * cutoffHz / sampleRate;
        double cosW0 = Math.Cos(w0);
        double alpha = Math.Sin(w0) / (2.0 * 0.7071); // Q = 0.7071 (Butterworth)

        double a0 = 1.0 + alpha;
        double b0 = ((1.0 + cosW0) / 2.0) / a0;
        double b1 = (-(1.0 + cosW0)) / a0;
        double b2 = ((1.0 + cosW0) / 2.0) / a0;
        double a1 = (-2.0 * cosW0) / a0;
        double a2 = (1.0 - alpha) / a0;

        double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            double x0 = samples[i];
            double y0 = b0 * x0 + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x0;
            y2 = y1; y1 = y0;
            samples[i] = y0;
        }
    }

    /// <summary>
    /// Noise gate vá»›i smooth attack/release.
    /// Äo noise floor tá»« 300ms Ä‘áº§u, mute samples dÆ°á»›i threshold.
    /// </summary>
    public static void NoiseGate(double[] samples, int sampleRate,
        double attackMs = 5, double releaseMs = 80)
    {
        int noiseFrames = Math.Min(sampleRate * 300 / 1000, samples.Length / 2);
        if (noiseFrames < 100) return;

        double noiseRms = 0;
        for (int i = 0; i < noiseFrames; i++)
            noiseRms += samples[i] * samples[i];
        noiseRms = Math.Sqrt(noiseRms / noiseFrames);

        double threshold = noiseRms * 2.5; // 2.5x noise â€” Ä‘á»§ sáº¡ch, Ã­t cáº¯t máº¥t giá»ng
        if (threshold < 0.001) threshold = 0.001;

        double attackCoeff = Math.Exp(-1.0 / (sampleRate * attackMs / 1000.0));
        double releaseCoeff = Math.Exp(-1.0 / (sampleRate * releaseMs / 1000.0));

        int windowSize = sampleRate / 50; // 20ms RMS window
        double envelope = 0;
        double gain = 0;

        for (int i = 0; i < samples.Length; i++)
        {
            double absSample = Math.Abs(samples[i]);

            if (absSample > envelope)
                envelope = attackCoeff * envelope + (1 - attackCoeff) * absSample;
            else
                envelope = releaseCoeff * envelope + (1 - releaseCoeff) * absSample;

            double targetGain = envelope > threshold ? 1.0 : envelope / threshold;
            targetGain = targetGain * targetGain; // smooth curve

            if (targetGain > gain)
                gain = attackCoeff * gain + (1 - attackCoeff) * targetGain;
            else
                gain = releaseCoeff * gain + (1 - releaseCoeff) * targetGain;

            samples[i] *= gain;
        }
    }

    /// <summary>
    /// Peak normalize tá»›i targetDb (VD: -1.0 dB).
    /// Tá»± Ä‘á»™ng tÃ¬m peak, scale lÃªn mÃ  khÃ´ng clip.
    /// </summary>
    public static void Normalize(double[] samples, double targetDb = -1.0)
    {
        double peak = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            double abs = Math.Abs(samples[i]);
            if (abs > peak) peak = abs;
        }
        if (peak < 0.0001) return;

        double targetLinear = Math.Pow(10.0, targetDb / 20.0);
        double gain = targetLinear / peak;

        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] *= gain;
            samples[i] = Math.Clamp(samples[i], -1.0, 1.0);
        }
    }

    /// <summary>
    /// Soft limiter (tanh) â€” trÃ¡nh clip, giá»¯ Ã¢m áº¥m, khÃ´ng táº¡p Ã¢m sá»‘.
    /// </summary>
    public static void SoftLimit(double[] samples, double ceiling = 0.95)
    {
        for (int i = 0; i < samples.Length; i++)
        {
            double x = samples[i] / ceiling;
            samples[i] = ceiling * (x / (1.0 + Math.Abs(x)));
        }
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    //  PCM â†” double[] conversion
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    private static double[] PcmToSamples(byte[] pcm)
    {
        int count = pcm.Length / 2;
        var samples = new double[count];
        for (int i = 0; i < count; i++)
        {
            short s = (short)(pcm[i * 2] | (pcm[i * 2 + 1] << 8));
            samples[i] = s / 32768.0;
        }
        return samples;
    }

    private static byte[] SamplesToPcm(double[] samples)
    {
        var pcm = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            int val = (int)(samples[i] * 32767.0);
            val = Math.Clamp(val, short.MinValue, short.MaxValue);
            pcm[i * 2] = (byte)(val & 0xFF);
            pcm[i * 2 + 1] = (byte)((val >> 8) & 0xFF);
        }
        return pcm;
    }

    /// <summary>RMS cá»§a PCM 16-bit mono (0..1). DÃ¹ng Ä‘á»ƒ bá» qua chunk quÃ¡ im láº·ng, trÃ¡nh STT hallucination.</summary>
    public static double GetRms(byte[] pcm16)
    {
        if (pcm16 == null || pcm16.Length < 2) return 0;
        int n = pcm16.Length / 2;
        double sum = 0;
        for (int i = 0; i < n; i++)
        {
            short s = (short)(pcm16[i * 2] | (pcm16[i * 2 + 1] << 8));
            double x = s / 32768.0;
            sum += x * x;
        }
        return Math.Sqrt(sum / n);
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    //  Legacy (giá»¯ cho tÆ°Æ¡ng thÃ­ch)
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    public static byte[] AmplifyPcm16(byte[] pcm, float gain)
    {
        if (gain <= 1f) return pcm;
        var result = new byte[pcm.Length];
        for (int i = 0; i < pcm.Length - 1; i += 2)
        {
            short sample = (short)(pcm[i] | (pcm[i + 1] << 8));
            int amplified = (int)(sample * gain);
            amplified = Math.Clamp(amplified, short.MinValue, short.MaxValue);
            result[i] = (byte)(amplified & 0xFF);
            result[i + 1] = (byte)((amplified >> 8) & 0xFF);
        }
        return result;
    }

    private static byte[] ResampleTo16k(byte[] raw)
    {
        var srcFmt = new WaveFormat(CaptureRate, BitsPerSample, Channels);
        using var inputStream = new RawSourceWaveStream(new MemoryStream(raw), srcFmt);
        var resampler = new WdlResamplingSampleProvider(inputStream.ToSampleProvider(), TargetSampleRate);
        var provider16 = resampler.ToWaveProvider16();
        using var outMs = new MemoryStream();
        var buf = new byte[provider16.WaveFormat.AverageBytesPerSecond];
        int n;
        while ((n = provider16.Read(buf, 0, buf.Length)) > 0)
            outMs.Write(buf, 0, n);
        return outMs.ToArray();
    }

    public void Dispose() => Stop();
}
