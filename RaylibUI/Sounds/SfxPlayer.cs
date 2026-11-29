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
    private readonly Queue<RlSound> _sequence = new();
    private RlSound? _sequencePlaying;

    /// <summary>
    /// Play one sound right away (on top of anything else playing)
    /// </summary>
    public void Play(string path)
    {
        Get(path)?.Play();
    }

    /// <summary>
    /// Play sounds one after another, e.g. a start sound, a repeated sound and an end sound.
    /// Replaces a sequence that is still playing.
    /// </summary>
    public void PlaySequence(IEnumerable<string> paths)
    {
        StopSequence();
        foreach (var path in paths)
        {
            var sound = Get(path);
            if (sound != null)
                _sequence.Enqueue(sound.Value);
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
        if (_sequencePlaying is { } playing && playing.IsPlaying()) return;

        _sequencePlaying = null;
        if (_sequence.Count == 0) return;

        var next = _sequence.Dequeue();
        next.Play();
        _sequencePlaying = next;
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
