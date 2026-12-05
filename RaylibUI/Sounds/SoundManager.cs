using Civ2engine;

namespace RaylibUI;

/// <summary>
/// Owns the sound effect and music players. Created once at start-up, after the audio device.
/// </summary>
public class SoundManager : IDisposable
{
    public SfxPlayer Effects { get; } = new();

    public MusicPlayer Music { get; } = new();

    /// <summary>
    /// Find a sound file by name (".wav" is added when the name has no extension).
    /// Each folder is searched in order, first its "Sound" subfolder, then the folder itself,
    /// so put scenario folders before the game's root folder.
    /// </summary>
    public static string? FindSound(string name, IEnumerable<string> folders)
    {
        var searchPaths = folders.SelectMany(f => new[] { Path.Combine(f, "Sound"), f });
        return Path.HasExtension(name)
            ? Utils.GetFilePath(name, searchPaths)
            : Utils.GetFilePath(name, searchPaths, "wav");
    }

    /// <summary>
    /// Button click sound of the menus before a game (menuok.wav), when the folders have it
    /// </summary>
    public void PlayMenuButton(IEnumerable<string> folders)
    {
        if (FindSound("menuok", folders) is { } path)
            Effects.Play(path);
    }

    /// <summary>
    /// Must be called once every frame
    /// </summary>
    public void Update()
    {
        Effects.Update();
        Music.Update();
    }

    public void Dispose()
    {
        Effects.Dispose();
        Music.Dispose();
    }
}
