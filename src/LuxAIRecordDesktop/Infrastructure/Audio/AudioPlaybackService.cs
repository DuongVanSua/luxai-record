using NAudio.Wave;

namespace LuxAI.Record.Desktop.Infrastructure.Audio;

public class AudioPlaybackService : IDisposable
{
    private WaveOutEvent? _waveOut;
    private Mp3FileReader? _reader;

    public bool IsPlaying => _waveOut?.PlaybackState == PlaybackState.Playing;
    public bool IsPaused  => _waveOut?.PlaybackState == PlaybackState.Paused;
    public string? CurrentFile { get; private set; }

    public TimeSpan Position
    {
        get => _reader?.CurrentTime ?? TimeSpan.Zero;
        set { if (_reader != null) _reader.CurrentTime = value; }
    }

    public TimeSpan TotalTime => _reader?.TotalTime ?? TimeSpan.Zero;

    public event Action? PlaybackStarted;
    public event Action? PlaybackFinished;

    /// <summary>
    /// PhÃ¡t file má»›i. Dispose file cÅ© mÃ  KHÃ”NG fire PlaybackFinished
    /// (trÃ¡nh race condition khi chuyá»ƒn bÃ i: NAudio dÃ¹ng SynchronizationContext.Post nÃªn
    /// PlaybackStopped cá»§a file cÅ© cÃ³ thá»ƒ Ä‘áº¿n UI thread SAU PlaybackStarted cá»§a file má»›i,
    /// khiáº¿n IsPlaying = false vÃ  timer bá»‹ dá»«ng).
    /// </summary>
    public void Play(string mp3Path)
    {
        DisposeCurrentSilently();   // unsubscribe trÆ°á»›c, stop sau â†’ PlaybackFinished khÃ´ng fire

        _reader  = new Mp3FileReader(mp3Path);
        _waveOut = new WaveOutEvent();
        _waveOut.PlaybackStopped += OnPlaybackStopped;
        _waveOut.Init(_reader);
        CurrentFile = mp3Path;
        _waveOut.Play();
        PlaybackStarted?.Invoke();
    }

    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        // Chá»‰ cháº¡y khi file káº¿t thÃºc tá»± nhiÃªn (khÃ´ng cháº¡y khi switch file vÃ¬ Ä‘Ã£ unsubscribe)
        PlaybackFinished?.Invoke();
    }

    public void Pause() => _waveOut?.Pause();

    public void Resume()
    {
        _waveOut?.Play();
        PlaybackStarted?.Invoke();
    }

    public void TogglePlayPause()
    {
        if (IsPlaying) Pause();
        else if (IsPaused) Resume();
    }

    /// <summary>Dá»«ng phÃ¡t (do user nháº¥n Stop). Fire PlaybackFinished Ä‘á»ƒ ViewModel cáº­p nháº­t UI.</summary>
    public void Stop()
    {
        DisposeCurrentSilently();
        PlaybackFinished?.Invoke();
    }

    /// <summary>Dispose mÃ  khÃ´ng fire PlaybackFinished â€” dÃ¹ng khi switch file hoáº·c app Ä‘Ã³ng.</summary>
    private void DisposeCurrentSilently()
    {
        if (_waveOut != null)
        {
            // Pháº£i unsubscribe TRÆ¯á»šC khi gá»i Stop/Dispose Ä‘á»ƒ NAudio khÃ´ng fire sá»± kiá»‡n ná»¯a
            _waveOut.PlaybackStopped -= OnPlaybackStopped;
            if (_waveOut.PlaybackState != PlaybackState.Stopped)
                _waveOut.Stop();
            _waveOut.Dispose();
            _waveOut = null;
        }
        if (_reader != null)
        {
            _reader.Dispose();
            _reader = null;
        }
        CurrentFile = null;
    }

    public void Dispose() => DisposeCurrentSilently();
}
