namespace Civ2engine.Units;

public enum UnitEffect
{
    /// <summary>
    /// Unit behaves as a partisan with attack bonus against non-combat units.
    /// </summary>
    Partisan = 1,
    
    /// <summary>
    /// Vulnerable to SDI defence
    /// </summary>
    SDIVulnerable = 2,
    
    /// <summary>
    /// Unit behaves as fanatics
    /// </summary>
    Fanatics = 4,
    
    /// <summary>
    /// Unit is free for specified government (since 
    /// </summary>
    FreeSupport = 8,

    /// <summary>
    /// The unit can only be built under the government with this index (Fanatics: Fundamentalism)
    /// </summary>
    RequiresGovernment = 16,

    /// <summary>
    /// The unit causes no unhappiness in its home city when it is abroad (Republic, Democracy): Fighters and Stealth Fighters
    /// </summary>
    NoWarUnhappiness = 32
}