using Civ2engine;
using Model.Constants;
using Model.Images;

namespace Model.Core.Cities;

public class Improvement
{
    public int Type { get; set; }

    //From RULES.TXT
    public string Name { get; set; }

    public int Cost { get; set; }
    public int Upkeep { get; set; }
    public int Prerequisite { get; set; }

    public int ExpiresAt { get; set; } = -1;
    
    public bool IsWonder { get; set; }

    /// <summary>
    /// Runtime state, not saved: a wonder is obsolete once any civilization knows the advance in <see cref="ExpiresAt"/>.
    /// Kept up to date by <c>WonderFunctions.UpdateObsolescence</c>, so tile and city calculations don't need the game.
    /// </summary>
    public bool IsObsolete { get; set; }
        
    public Dictionary<Effects,int> Effects { get; } = new ();
    public List<CityTerrainEffect> TerrainEffects { get; set; } = new();
    public List<HappinessEffect> HappinessEffects { get; } = new();
    public List<ProvidedImprovement> ProvidedImprovements { get; } = new();
    public IImageSource? Icon { get; set; }
}