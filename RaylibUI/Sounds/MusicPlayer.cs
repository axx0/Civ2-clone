using System.Runtime.InteropServices;
using Raylib_CSharp.Audio;

namespace RaylibUI;

/// <summary>
/// Plays one music track at a time, streamed from the file (menu loop now, game music later)
/// </summary>
public unsafe class MusicPlayer : IDisposable
{
    private Music _music;
    private bool _loaded;
    // Raylib streams from this memory for as long as the track plays, so it is kept outside the managed heap
    private void* _data;

    /// <summary>
    /// The file being played, null when nothing is
    /// </summary>
    public string? CurrentPath { get; private set; }

    /// <summary>
    /// Start a track. Keeps playing if it is already the current one.
    /// </summary>
    /// <returns>false if the file could not be played</returns>
    public bool Play(string path, bool loop = true)
    {
        if (_loaded && string.Equals(path, CurrentPath, StringComparison.OrdinalIgnoreCase))
            return true;

        Stop();

        byte[] bytes;
        try
        {
            bytes = File.ReadAllBytes(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"Music could not be loaded: {path}");
            return false;
        }

        var type = Path.GetExtension(path).ToLowerInvariant();
        if (type == ".wav")
            bytes = ToPcm16Wav(bytes);

        _data = NativeMemory.Alloc((nuint)bytes.Length);
        var data = new Span<byte>(_data, bytes.Length);
        bytes.CopyTo(data);

        // Lower case type for the same reason as in SfxPlayer (raylib doesn't accept "*.Wav")
        _music = Music.LoadFromMemory(type, data);
        if (_music.FrameCount == 0)
        {
            Console.WriteLine($"Music could not be loaded: {path}");
            FreeData();
            return false;
        }

        _music.Looping = loop;
        _music.PlayStream();        _loaded = true;
        CurrentPath = path;
        return true;
    }

    public void Stop()
    {
        if (_loaded)
        {
            _music.StopStream();
            _music.UnloadStream();
            _loaded = false;
        }

        FreeData();
        CurrentPath = null;
    }

    /// <summary>
    /// Must be called every frame to keep the stream fed
    /// </summary>
    public void Update()
    {
        if (_loaded)
            _music.UpdateStream();
    }

    /// <summary>
    /// Raylib can't stream 8-bit WAV files (they play silently), and the original game's files are 8-bit,
    /// so every WAV is rebuilt as a 16-bit WAV in memory. A file raylib can't read is returned unchanged.
    /// </summary>
    private static byte[] ToPcm16Wav(byte[] bytes)
    {
        // Loading a Wave decodes it (raylib gives 16-bit samples for WAV files whatever the file's own format)
        var wave = Wave.LoadFromMemory(".wav", bytes);
        try
        {
            if (wave.FrameCount == 0)
                return bytes;

            if (wave.SampleSize != 16)
                wave.Format((int)wave.SampleRate, 16, (int)wave.Channels);
            var channels = (int)wave.Channels;
            var sampleRate = (int)wave.SampleRate;
            var dataLength = (int)wave.FrameCount * channels * 2;

            var result = new byte[44 + dataLength];
            using (var writer = new BinaryWriter(new MemoryStream(result)))
            {
                writer.Write("RIFF"u8);
                writer.Write(36 + dataLength);
                writer.Write("WAVE"u8);
                writer.Write("fmt "u8);
                writer.Write(16);                       // fmt chunk size
                writer.Write((short)1);                 // PCM
                writer.Write((short)channels);
                writer.Write(sampleRate);
                writer.Write(sampleRate * channels * 2); // bytes per second
                writer.Write((short)(channels * 2));    // bytes per frame
                writer.Write((short)16);                // bits per sample
                writer.Write("data"u8);
                writer.Write(dataLength);
            }

            new ReadOnlySpan<byte>((void*)wave.Data, dataLength).CopyTo(result.AsSpan(44));
            return result;
        }
        finally
        {
            wave.Unload();
        }
    }

    private void FreeData()
    {
        if (_data == null) return;
        NativeMemory.Free(_data);
        _data = null;
    }

    public void Dispose()
    {
        Stop();
    }
}
