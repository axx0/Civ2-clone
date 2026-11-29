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
    /// The files to play in order
    /// </summary>
    /// <param name="cycles">How many times a repeated main part plays (number of attack animation cycles)</param>
    public IEnumerable<string> Files(int cycles = 1)
    {
        if (Start != null) yield return Start;
        if (Main != null)
        {
            var count = RepeatMain ? Math.Max(1, cycles) : 1;
            for (var i = 0; i < count; i++)
                yield return Main;
        }
        if (End != null) yield return End;
    }
}

/// <summary>
/// Names of the sound events in Sounds.json
/// </summary>
public static class SoundEvents
{
    // Events that don't depend on the unit
    public const string Move = "Move";
    public const string IllegalMove = "IllegalMove";

    // Unit events
    public const string Attack = "Attack";
    public const string AttackAir = "AttackAir";
    public const string Died = "Died";
    public const string OutOfFuel = "OutOfFuel";
    public const string LostAtSea = "LostAtSea";
    public const string ArrivedInCity = "ArrivedInCity";
    public const string Spy = "Spy";
}
