using System.Media;
using ToneWin.Windows.Models;

namespace ToneWin.Windows.Services;

public sealed class TonePlaybackService : IDisposable
{
    private readonly SoundPlayer _player = new();
    private readonly object _sync = new();

    private CancellationTokenSource? _playbackCts;
    private MemoryStream? _activeStream;
    private bool _isPlaying;

    public event EventHandler<bool>? PlaybackStateChanged;

    public bool IsPlaying
    {
        get
        {
            lock (_sync)
            {
                return _isPlaying;
            }
        }
    }

    public void Play(IReadOnlyList<ToneSequence> sequences, IReadOnlyList<ToneDefinition> tones, PlaybackTimings timings)
    {
        if (sequences.Count == 0)
        {
            throw new InvalidOperationException("Add at least one two-tone sequence before playing.");
        }

        Dictionary<string, ToneDefinition> toneLookup = tones.ToDictionary(tone => tone.Id, StringComparer.OrdinalIgnoreCase);
        WaveRenderResult rendered = ToneWaveRenderer.Render(sequences, toneLookup, timings);

        Stop();

        CancellationTokenSource playbackCts = new();
        MemoryStream stream = new(rendered.Data, writable: false);

        try
        {
            lock (_sync)
            {
                _playbackCts = playbackCts;
                _activeStream = stream;
                _player.Stream = _activeStream;
                _player.Load();
                _player.Play();
                _isPlaying = true;
            }
        }
        catch
        {
            lock (_sync)
            {
                _playbackCts = null;
                _activeStream = null;
                _isPlaying = false;
                _player.Stream = null;
            }

            playbackCts.Dispose();
            stream.Dispose();
            throw;
        }

        PlaybackStateChanged?.Invoke(this, true);
        _ = MonitorPlaybackAsync(rendered.Duration + TimeSpan.FromMilliseconds(150), playbackCts.Token);
    }

    public void Stop()
    {
        CancellationTokenSource? cts;
        MemoryStream? stream;
        bool wasPlaying;

        lock (_sync)
        {
            cts = _playbackCts;
            stream = _activeStream;
            wasPlaying = _isPlaying;

            _playbackCts = null;
            _activeStream = null;
            _isPlaying = false;
            _player.Stop();
            _player.Stream = null;
        }

        cts?.Cancel();
        cts?.Dispose();
        stream?.Dispose();

        if (wasPlaying)
        {
            PlaybackStateChanged?.Invoke(this, false);
        }
    }

    public void Dispose()
    {
        Stop();
        _player.Dispose();
    }

    private async Task MonitorPlaybackAsync(TimeSpan duration, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(duration, cancellationToken);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        Stop();
    }
}
