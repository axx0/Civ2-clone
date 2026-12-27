namespace Model.Core.GameRules
{
    public class Government : IGovernmentTitles
    {
        public string Name { get; set; }
        public string TitleMale { get; set; }
        public string TitleFemale { get; set; }
        public int Level { get; set; }
        public int NumberOfFreeUnitsPerCity { get; set; }
        public int[] UnitTypesAlwaysFree { get; set; }
        public int Distance { get; set; }
        public int SettlersConsumption { get; set; }

        public Dictionary<string, int> MaxRates { get; set; }

        /// <summary>
        /// The highest percentage any of the tax, luxury and science rates can be set to (the sliders of the tax rate window).
        /// Fundamentalism's lower science entry in <see cref="MaxRates"/> is the effective science rate, not a slider limit.
        /// </summary>
        public int MaxRatePercent => MaxRates.GetValueOrDefault("Tax", 10) * 10;
        
        public Dictionary<string, int> GlobalResourceWastage { get; set; }
    }
}