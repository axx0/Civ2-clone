namespace Model.Core.Cities;

/// <summary>
/// Which cities the effect of a wonder reaches.
/// </summary>
public enum WonderEffectScope
{
    /// <summary>Only the city that has the wonder</summary>
    City = 0,

    /// <summary>The cities of the owner on the same continent (island) as the city that has the wonder</summary>
    Continent = 1,

    /// <summary>Every city of the owner</summary>
    Civilization = 2,

    /// <summary>Every city of every civilization</summary>
    Global = 3
}
