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
        
        EliminateIndustrialPollution = 20,
        IndustrialPollutionModifier = 21,
        EliminatePopulationPollution = 22,
        PopulationPollutionModifier = 23,
        
        EpochTech = 50
    }
}