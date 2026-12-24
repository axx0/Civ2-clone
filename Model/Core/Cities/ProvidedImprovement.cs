namespace Model.Core.Cities;

/// <summary>
/// A wonder acts as if the cities it reaches had this improvement, without the improvement being added to them
/// (e.g. the Pyramids act as a granary in every city of the owner).
/// </summary>
public class ProvidedImprovement
{
    /// <summary>The improvement (index in the rules) the cities act as if they had</summary>
    public int Improvement { get; set; }

    /// <summary>Which cities the wonder gives it to</summary>
    public WonderEffectScope Scope { get; set; } = WonderEffectScope.City;
}
