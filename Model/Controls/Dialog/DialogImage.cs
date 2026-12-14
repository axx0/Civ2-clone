using System.Numerics;
using Model.Core.Cities;
using Model.Core.Units;
using Model.Images;

namespace Model.Controls;

/// <summary>
/// One picture shown in a dialog (or another image box). A dialog can show several, drawn in order,
/// each placed at its offset. The image box works out its own size from all of them.
/// </summary>
public abstract record DialogImage
{
    public float Scale { get; init; } = 1f;

    /// <summary>
    /// Position in the image box, in pixels (not scaled with <see cref="Scale"/>).
    /// </summary>
    public Vector2 Offset { get; init; } = Vector2.Zero;
}

/// <summary>
/// An icon or a picture from a DLL, by its name in the interface's PicSources.
/// </summary>
public record DialogPicture(string Key, int Index = 0) : DialogImage
{
    /// <summary>
    /// Civ whose light colour replaces the picture's pink (255, 0, 255); null = the picture is shown as it is.
    /// </summary>
    public int? RecolourCivId { get; init; }
}

/// <summary>
/// An image that isn't reached by a PicSources name (e.g. improvement icons, advance images).
/// </summary>
public record DialogSourceImage(IImageSource Source) : DialogImage;

/// <summary>
/// A unit in the game, with its shield and health bar.
/// </summary>
public record DialogUnit(IUnit Unit) : DialogImage
{
    public bool ShowShield { get; init; } = true;

    /// <summary>
    /// Only drawn when the shield is shown.
    /// </summary>
    public bool ShowHealthBar { get; init; } = true;

    /// <summary>
    /// Hit points shown by the health bar; null = the unit's current hit points.
    /// </summary>
    public int? HitPoints { get; init; }

    /// <summary>
    /// Civ whose colours the shield has; null = the unit's owner.
    /// </summary>
    public int? ShieldCivId { get; init; }

    // The extras are as the unit is, unless set

    /// <summary>
    /// Order letter on the shield.
    /// </summary>
    public bool ShowOrder { get; init; } = true;

    /// <summary>
    /// Order letter to show; null = the unit's order (F, S, ... or "-").
    /// </summary>
    public string? OrderText { get; init; }

    /// <summary>
    /// Second shield behind the first; null = when more units are on the unit's tile.
    /// </summary>
    public bool? Stacked { get; init; }

    /// <summary>
    /// Fortification drawn over the unit; null = when the unit is fortified.
    /// </summary>
    public bool? Fortified { get; init; }

    /// <summary>
    /// Unit drawn gray as sleeping; null = when the unit is sleeping.
    /// </summary>
    public bool? Sleeping { get; init; }
}

/// <summary>
/// A unit type from Rules.txt.
/// </summary>
public record DialogUnitType(UnitDefinition Definition) : DialogImage
{
    public bool ShowShield { get; init; } = true;

    /// <summary>
    /// Only drawn when the shield is shown.
    /// </summary>
    public bool ShowHealthBar { get; init; } = false;

    /// <summary>
    /// Hit points shown by the health bar; null = full.
    /// </summary>
    public int? HitPoints { get; init; }

    /// <summary>
    /// Civ whose colours the shield has; null = the current (local) player.
    /// </summary>
    public int? ShieldCivId { get; init; }

    // A unit type has no state, so the extras are off unless set

    /// <summary>
    /// Order letter on the shield.
    /// </summary>
    public bool ShowOrder { get; init; } = false;

    /// <summary>
    /// Order letter to show when <see cref="ShowOrder"/> is on.
    /// </summary>
    public string OrderText { get; init; } = "-";

    /// <summary>
    /// Second shield behind the first.
    /// </summary>
    public bool Stacked { get; init; } = false;

    /// <summary>
    /// Fortification drawn over the unit.
    /// </summary>
    public bool Fortified { get; init; } = false;

    /// <summary>
    /// Unit drawn gray as sleeping.
    /// </summary>
    public bool Sleeping { get; init; } = false;
}

/// <summary>
/// A city as it looks on the map (its style, epoch and size), with its flag and size box.
/// </summary>
public record DialogCity(City City) : DialogImage
{
    public bool ShowFlag { get; init; } = true;
    public bool ShowSize { get; init; } = true;
}
