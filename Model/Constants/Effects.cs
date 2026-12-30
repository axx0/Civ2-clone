namespace Model.Constants
{
    public enum Effects
    {
        Unknown = 0,
        Unique = 1,
        Capital = 2,
        FoodStorage = 3,
        Veteran = 4,
        ContentFace = 5,
        HappyFace = 6,
        TaxMultiplier = 7,
        LuxMultiplier = 8,
        ScienceMultiplier = 9,
        Walled = 10,
        AirDefence = 11,
        SeaDefence = 12,
        MissileDefence = 13,
        ReduceCorruption = 14,
        ShieldMultiplier = 15,
        OceanRequired = 16,
        PowerPlantMultiplier = 17,
        /// <summary>Nobody in the city is unhappy (Shakespeare's Theatre)</summary>
        NoUnhappy = 18,
        /// <summary>Extra movement (in whole moves) for all sea units of the owner (Lighthouse)</summary>
        SeaMovement = 19,
        /// <summary>Triremes of the owner can't be lost at sea (Lighthouse)</summary>
        SafeTriremes = 24,
        /// <summary>Gives the owner an advance known by two other civilizations (Great Library)</summary>
        GreatLibrary = 25,
        /// <summary>Extra defense in percent of the owner's units against barbarian attackers (Great Wall)</summary>
        BarbarianDefence = 26,
        /// <summary>Units of this domain (value) that win a battle always become veterans (Sun Tzu's War Academy)</summary>
        VeteranOnWin = 27,
        /// <summary>Obsolete units of the owner are replaced by newer types (Leonardo's Workshop)</summary>
        UnitUpgrade = 28,
        /// <summary>Improvements of the owner whose upkeep is at most this many gold cost nothing (Adam Smith's Trading Co.)</summary>
        FreeUpkeep = 29,
        /// <summary>Number of advances the owner gets at once when the wonder is completed (Darwin's Voyage)</summary>
        FreeAdvances = 30,
        /// <summary>Index of a unit type that can only be built while this wonder is built and active, by civilizations that know its advance (Manhattan Project: Nuclear Msl.)</summary>
        EnablesUnit = 31,
        /// <summary>When the wonder is completed every civilization sees the whole map as it is (Apollo Program); the wonder's effect is permanent</summary>
        RevealsMap = 32,
        /// <summary>Lets the city grow beyond a size limit from rules.txt: 1 = the size an Aqueduct is needed beyond, 2 = the size a Sewer System is needed beyond</summary>
        RaisesSizeLimit = 33,
        /// <summary>The city's surplus shields become gold each turn and nothing is built while this is in production (Capitalization)</summary>
        ShieldsToGold = 34,
        /// <summary>The improvement reduces the unhappiness that military units abroad cause in its city, by the government's PoliceRelief (Police Station)</summary>
        ReducesUnitUnhappiness = 35,
        /// <summary>The owner can choose any government after a revolution, also one whose advance is not known (Statue of Liberty)</summary>
        AllGovernmentsAvailable = 36,
        /// <summary>The owner's Anarchy lasts one turn (Statue of Liberty)</summary>
        ShortAnarchy = 37,
        
        EliminateIndustrialPollution = 20,
        IndustrialPollutionModifier = 21,
        EliminatePopulationPollution = 22,
        PopulationPollutionModifier = 23,
        
        EpochTech = 50
    }
}