namespace Model.Constants
{
    /// <summary>
    /// What the rules of a government are made of. The values are set from the scripts (governments.lua), like the effects
    /// of improvements: <c>civ.getGovernment(n).Effects.Add(civ.core.GovernmentEffects.MaxRate, 70)</c>.
    /// </summary>
    public enum GovernmentEffects
    {
        Unknown = 0,

        /// <summary>The highest percentage the tax, luxury and science rates can be set to (the sliders of the tax rate window)</summary>
        MaxRate = 1,

        /// <summary>Not 0: the trade of the cities is lost, they collect no taxes and do no research (Anarchy). Only the entertainers still give luxury.</summary>
        NoCommerce = 2,

        /// <summary>Not 0: the improvements cost no upkeep (Anarchy)</summary>
        NoUpkeep = 3,

        /// <summary>
        /// Not 0: improvements (not wonders) that make unhappy citizens content give one gold per citizen they make content
        /// instead of costing upkeep (Fundamentalism)
        /// </summary>
        Tithes = 4,

        /// <summary>Unhappy citizens one military unit in a city makes content (martial law: Anarchy, Despotism, Monarchy, Communism)</summary>
        MartialLawPerUnit = 5,

        /// <summary>How many units in a city count for martial law</summary>
        MartialLawMaxUnits = 6,

        /// <summary>Citizens made unhappy by each military unit outside the cities of its home city (Republic, Democracy)</summary>
        UnhappyPerUnitAbroad = 7,

        /// <summary>How many units of a city can be abroad before they make citizens unhappy (Republic: the first one)</summary>
        FreeUnitsAbroad = 8,

        /// <summary>
        /// Citizens fewer that the units abroad make unhappy in a city with an improvement that has the ReducesUnitUnhappiness effect
        /// (Democracy: the Police Station helps; it does nothing under the other governments)
        /// </summary>
        PoliceRelief = 9,

        /// <summary>
        /// Index of the advance a civilization must know to choose this government after a revolution (Monarchy: the advance Monarchy).
        /// A government without it (Despotism) can always be chosen. Not needed with the Statue of Liberty.
        /// </summary>
        RequiresAdvance = 10,

        /// <summary>Not 0: the government can't be chosen after a revolution (Anarchy)</summary>
        NotChoosable = 11,

        /// <summary>Turns between two "Oedo years", the turns at which Anarchy ends (a rule of Anarchy)</summary>
        OedoCycle = 12,

        /// <summary>The remainder of the turn number divided by <see cref="OedoCycle"/> in an Oedo year (a rule of Anarchy)</summary>
        OedoOffset = 13,

        /// <summary>The most turns Anarchy can last (a rule of Anarchy)</summary>
        MaxAnarchyTurns = 14,
    }
}
