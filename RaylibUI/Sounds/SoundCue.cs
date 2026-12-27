namespace RaylibUI;

/// <summary>
/// A sound made of up to three parts: Start (once), Main (once, or once per attack animation cycle) and End (once).
/// Parts are file names as written in Sounds.json or @SOUNDS, not yet looked up.
/// </summary>
public record SoundCue(string? Start, string? Main, bool RepeatMain, string? End)
{
    public static SoundCue Single(string file) => new(null, file, false, null);

    /// <summary>
    /// No sound (overrides a built-in one)
    /// </summary>
    public static readonly SoundCue Silent = new(null, null, false, null);

    /// <summary>
    /// A repeated part plays at most this many times, however many attack animation cycles there are
    /// </summary>
    public const int MaxRepeats = 3;

    /// <summary>
    /// A repeated part is cut off after this long the first time, and after <see cref="RepeatSeconds"/>
    /// each time after that; the next one starts right away. A single play is never cut off.
    /// </summary>
    public const double FirstRepeatSeconds = 1.0;
    public const double RepeatSeconds = 0.5;

    /// <summary>
    /// The files to play in order
    /// </summary>
    /// <param name="cycles">How many attack animation cycles the unit went through</param>
    public IEnumerable<string> Files(int cycles = 1) => Steps(cycles).Select(s => s.File);

    /// <summary>
    /// The files to play in order, with the time after which each is cut off (null: played to the end)
    /// </summary>
    /// <param name="cycles">How many attack animation cycles the unit went through (one cycle plays the repeated part once,
    /// more than <see cref="MaxRepeats"/> cycles still play it <see cref="MaxRepeats"/> times)</param>
    public IEnumerable<SoundStep> Steps(int cycles)
    {
        if (Start != null) yield return new SoundStep(Start, null);
        if (Main != null)
        {
            var count = RepeatMain ? Math.Clamp(cycles, 1, MaxRepeats) : 1;
            for (var i = 0; i < count; i++)
            {
                double? limit = null;
                if (count > 1)
                    limit = i == 0 ? FirstRepeatSeconds : RepeatSeconds;
                yield return new SoundStep(Main, limit);
            }
        }
        if (End != null) yield return new SoundStep(End, null);
    }
}

/// <summary>
/// One file of a sequence
/// </summary>
/// <param name="File">File name or path</param>
/// <param name="MaxSeconds">Cut off after this long (null: played to the end)</param>
public readonly record struct SoundStep(string File, double? MaxSeconds);

/// <summary>
/// Names of the sound events in Sounds.json
/// </summary>
public static class SoundEvents
{
    // Events that don't depend on the unit
    public const string Move = "Move";
    public const string IllegalMove = "IllegalMove";
    public const string CityBuilt = "CityBuilt";
    public const string CityCaptured = "CityCaptured";
    public const string CityWindowClosed = "CityWindowClosed";
    public const string CityButton = "CityButton";
    public const string SellImprovement = "SellImprovement";
    public const string SellRefused = "SellRefused";
    public const string CivilDisorder = "CivilDisorder";
    public const string Purchase = "Purchase";
    public const string NewGovernment = "NewGovernment";

    // Unit events
    public const string Attack = "Attack";
    public const string AttackAir = "AttackAir";
    public const string Died = "Died";
    public const string OutOfFuel = "OutOfFuel";
    public const string LostAtSea = "LostAtSea";
    public const string ArrivedInCity = "ArrivedInCity";
    public const string Spy = "Spy";
}
