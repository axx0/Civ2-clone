using Model.Constants;

namespace Model.Core.Cities;

/// <summary>
/// What a building or wonder does for the mood of citizens, with the conditions it depends on.
/// Several can be added to one improvement, e.g. a temple: 1 content, +1 more with Mysticism.
/// </summary>
public class HappinessEffect
{
    /// <summary>
    /// <see cref="Constants.Effects.ContentFace"/> (unhappy citizens become content),
    /// <see cref="Constants.Effects.HappyFace"/> (citizens become happy) or
    /// <see cref="Constants.Effects.NoUnhappy"/>
    /// </summary>
    public Effects Effect { get; set; }

    /// <summary>Number of citizens affected (may be negative to cancel part of another effect)</summary>
    public int Value { get; set; }

    /// <summary>The owner must know this advance, -1 for none</summary>
    public int Tech { get; set; } = -1;

    /// <summary>Only under this government, -1 for any</summary>
    public int Government { get; set; } = -1;

    /// <summary>For wonders: applies to every city of the owner, not only to the city that has it</summary>
    public bool AllCities { get; set; }

    /// <summary>Doubles the content effect of this improvement (index) in every city of the owner (Oracle)</summary>
    public int Doubles { get; set; } = -1;

    /// <summary>Acts as if every city of the owner had this improvement (index) (Michelangelo's Chapel)</summary>
    public int Provides { get; set; } = -1;
}
