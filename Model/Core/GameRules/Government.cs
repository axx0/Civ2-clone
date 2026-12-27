using Model.Constants;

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

        /// <summary>
        /// Effective rate limits that a government has besides the limit of the sliders (Fundamentalism: "Science", in tens of
        /// percent, from Rules.txt). The rules of a government that the scripts define are in <see cref="Effects"/>.
        /// </summary>
        public Dictionary<string, int> MaxRates { get; set; }

        /// <summary>
        /// The rules of the government, set by governments.lua (<c>civ.getGovernment(n).Effects</c>).
        /// </summary>
        public Dictionary<GovernmentEffects, int> Effects { get; } = new();

        /// <summary>
        /// The highest percentage any of the tax, luxury and science rates can be set to (the sliders of the tax rate window).
        /// Without a rule from the scripts there is no limit.
        /// </summary>
        public int MaxRatePercent => Effects.GetValueOrDefault(GovernmentEffects.MaxRate, 100);
        
        public Dictionary<string, int> GlobalResourceWastage { get; set; }
    }
}