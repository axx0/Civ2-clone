using Raylib_CSharp;
using Raylib_CSharp.Audio;
using RlSound = Raylib_CSharp.Audio.Sound;

namespace RaylibUI;

/// <summary>
/// Plays short sound effects. Each file is loaded once and kept for the rest of the session.
/// </summary>
public class SfxPlayer : IDisposable
{
    // A null value means the file was tried and could not be loaded, so it isn't retried every time
    private readonly Dictionary<string, RlSound?> _sounds = new(StringComparer.OrdinalIgnoreCase);
    private readonly Queue<(RlSound Sound, double? MaxSeconds)> _sequence = new();
    private RlSound? _sequencePlaying;
    private double _stepStarted;
    private double? _stepMaxSeconds;

    /// <summary>
    /// Play one sound right away (on top of anything else playing)
    /// </summary>
    public void Play(string path)
    {
        Get(path)?.Play();
    }

    /// <summary>
    /// Play sounds one after another, e.g. a start sound, a repeated sound and an end sound. A step with a time
    /// limit is stopped after that long and the next starts. Replaces a sequence that is still playing.
    /// </summary>
    public void PlaySequence(IEnumerable<SoundStep> steps)
    {
        StopSequence();
        foreach (var step in steps)
        {
            var sound = Get(step.File);
            if (sound != null)
                _sequence.Enqueue((sound.Value, step.MaxSeconds));
        }

        Update();
    }

    public void StopSequence()
    {
        _sequence.Clear();
        _sequencePlaying?.Stop();
        _sequencePlaying = null;
    }

    /// <summary>
    /// Must be called every frame to move a sequence on to its next sound
    /// </summary>
    public void Update()
    {
        var now = Time.GetTime();
        if (_sequencePlaying is { } playing && playing.IsPlaying())
        {
            if (_stepMaxSeconds == null || now - _stepStarted < _stepMaxSeconds) return;
            playing.Stop();
        }

        _sequencePlaying = null;
        if (_sequence.Count == 0) return;

        // Stop first, so the same sound repeated starts again from its beginning
        var (next, maxSeconds) = _sequence.Dequeue();
        next.Stop();
        next.Play();
        _sequencePlaying = next;
        _stepStarted = now;
        _stepMaxSeconds = maxSeconds;
    }

    private RlSound? Get(string path)
    {
        if (_sounds.TryGetValue(path, out var cached))
            return cached;

        RlSound? sound = null;
        try
        {
            // Raylib picks the decoder from the file type and only accepts ".wav" or ".WAV" as is,
            // so ToT files named "*.Wav" are passed with a lower case type
            var wave = Wave.LoadFromMemory(Path.GetExtension(path).ToLowerInvariant(), File.ReadAllBytes(path));
            if (wave.FrameCount > 0)
            {
                sound = RlSound.LoadFromWave(wave);
            }
            wave.Unload();
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        if (sound == null)
            Console.WriteLine($"Sound could not be loaded: {path}");

        _sounds[path] = sound;
        return sound;
    }

    public void Dispose()
    {
        StopSequence();
        foreach (var sound in _sounds.Values)
        {
            if (sound == null) continue;
            sound.Value.Stop();
            sound.Value.Unload();
        }
        _sounds.Clear();
    }
}
