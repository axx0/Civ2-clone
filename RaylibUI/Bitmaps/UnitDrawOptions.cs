namespace RaylibUI;

/// <summary>
/// Which parts of a unit are drawn (see <see cref="ImageUtils.GetUnitTextures"/>). The defaults are the map's look:
/// everything shown, and the extras (order letter, stacked shield, fortification, sleeping shade) as they are
/// for the unit. A unit type has no state, so its extras are off unless set here.
/// </summary>
public sealed record UnitDrawOptions
{
    /// <summary>
    /// Everything as the unit is, as on the map.
    /// </summary>
    public static readonly UnitDrawOptions Map = new();

    /// <summary>
    /// Shield (with its shadow, stack, health bar and order letter).
    /// </summary>
    public bool ShowShield { get; init; } = true;

    public bool ShowHealthBar { get; init; } = true;

    /// <summary>
    /// Order letter on the shield.
    /// </summary>
    public bool ShowOrder { get; init; } = true;

    /// <summary>
    /// Order letter to show; null = the unit's order (F, S, ... or "-"), "-" for a unit type.
    /// </summary>
    public string? OrderText { get; init; }

    /// <summary>
    /// Second shield behind the first; null = when more units are on the unit's tile (never for a unit type).
    /// </summary>
    public bool? Stacked { get; init; }

    /// <summary>
    /// Fortification drawn over the unit; null = when the unit is fortified (never for a unit type).
    /// </summary>
    public bool? Fortified { get; init; }

    /// <summary>
    /// Unit drawn gray as sleeping; null = when the unit is sleeping (never for a unit type).
    /// </summary>
    public bool? Sleeping { get; init; }

    /// <summary>
    /// Hit points shown by the health bar; null = the unit's own (full for a unit type).
    /// </summary>
    public int? HitPoints { get; init; }

    /// <summary>
    /// Civ whose colours the shield has; null = the unit's owner (or the civ given for a unit type).
    /// </summary>
    public int? ShieldCivId { get; init; }
}
