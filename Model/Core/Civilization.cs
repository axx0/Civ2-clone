using Model.Constants;
using Model.Core.Advances;
using Model.Core.Cities;
using Model.Core.Units;

namespace Model.Core
{
    public class Civilization
    {
        public int TribeId { get; set; }
        public int Id { get; set; }
        public bool Alive { get; set; }
        public int CityStyle { get; set; }

        public int Epoch { get; set; }
        public string LeaderName { get; set; }
        public int LeaderGender { get; set; }
        public string LeaderTitle { get; set; }
        public string TribeName { get; set; }
        public string Adjective { get; set; }
        public int Money { get; set; }
        
        public int Science { get; set; }
        public int ReseachingAdvance { get; set; } = -1;

        /// <summary>
        /// The highest population milestone (100,000, 200,000... 1,000,000, 2,000,000...) that was announced.
        /// It only goes up, so each milestone is announced once per game. -1 until first worked out
        /// </summary>
        public int PopulationMilestone { get; set; } = -1;
        public bool[] Advances { get; set; }
        public int ScienceRate { get; set; }
        public int TaxRate { get; set; }

        public int Government { get; set; }

        public bool AnyUnitsAwaitingOrders => Units.Any(unit => unit.AwaitingOrders);
        
        public int LuxRate => 100 - TaxRate - ScienceRate;

        /// <summary>
        /// Brings the rates within the maximum of the government (percent), e.g. after a government change.
        /// Tax and science are lowered to the maximum first; when that leaves luxuries above it, the excess goes to tax and then science.
        /// </summary>
        public void LimitRates(int maxPercent)
        {
            TaxRate = Math.Min(TaxRate, maxPercent);
            ScienceRate = Math.Min(ScienceRate, maxPercent);

            var excess = LuxRate - maxPercent;
            if (excess <= 0) return;

            var toTax = Math.Min(excess, maxPercent - TaxRate);
            TaxRate += toTax;
            excess -= toTax;
            ScienceRate += Math.Min(excess, maxPercent - ScienceRate);
        }

        public string[] Titles { get; set; }

        private readonly List<Unit> _units = new();
        private readonly List<City> _cities = new();

        /// <summary>
        /// Units owned by this civilization. Maintained automatically by <see cref="Unit.Owner"/>.
        /// </summary>
        public IReadOnlyList<Unit> Units => _units;
        
        public int[] CasualtiesPerUnitType { get; set; }

        /// <summary>
        /// Cities owned by this civilization. Maintained automatically by <see cref="City.Owner"/>.
        /// </summary>
        public IReadOnlyList<City> Cities => _cities;

        /// <summary>
        /// New units of this domain are veterans because of a wonder the civilization owns that isn't obsolete
        /// (a Veteran effect on a wonder reaches every city, like the Lighthouse for sea units).
        /// </summary>
        public bool WonderMakesVeterans(int unitDomain) => WonderEffectForDomain(Effects.Veteran, unitDomain);

        /// <summary>
        /// An active wonder of this civilization has the effect with the unit domain as its value
        /// (e.g. <see cref="Effects.VeteranOnWin"/> for ground units).
        /// </summary>
        public bool WonderEffectForDomain(Effects effect, int unitDomain) =>
            _cities.Any(city => city.OrderedImprovements.Values.Any(i => i.IsWonder && !i.IsObsolete &&
                i.Effects.TryGetValue(effect, out var domain) && domain == unitDomain));

        /// <summary>
        /// Gold per turn the improvement costs this civilization: its upkeep, or nothing when a wonder pays it
        /// (Adam Smith's Trading Co. pays the improvements that cost 1 gold, not the dearer ones).
        /// </summary>
        public int UpkeepOf(Improvement improvement) =>
            improvement.Upkeep <= WonderEffect(Effects.FreeUpkeep) ? 0 : improvement.Upkeep;

        /// <summary>
        /// Sum of an effect of the wonders this civilization owns that haven't become obsolete
        /// (effects that reach the whole civilization, like the Lighthouse's extra sea movement).
        /// </summary>
        public int WonderEffect(Effects effect)
        {
            var total = 0;
            foreach (var city in _cities)
            {
                foreach (var improvement in city.OrderedImprovements.Values)
                {
                    if (improvement.IsWonder && !improvement.IsObsolete &&
                        improvement.Effects.TryGetValue(effect, out var value))
                    {
                        total += value;
                    }
                }
            }
            return total;
        }

        internal void AttachUnit(Unit unit) => _units.Add(unit);
        internal void DetachUnit(Unit unit) => _units.Remove(unit);
        internal void AttachCity(City city) => _cities.Add(city);
        internal void DetachCity(City city) => _cities.Remove(city);

        public PlayerType PlayerType { get; set; }

        /// <summary>
        /// Recorded every 2 turns
        /// </summary>
        public List<int> PowerRating { get; set; } = new();
        public int PowerRank { get; set; }
        public int NormalColour { get; set; }
        
        public AdvanceGroupAccess[] AllowedAdvanceGroups { get; set; }
        public Dictionary<Effects, int> GlobalEffects { get; } = new();
        public ThroneRoom ThroneRoom { get; set; } = new();
        public int Betrayals { get; set; }
        public int FutureTechCount { get; set; }
        public int Patience { get; set; }

        public int[] Attitude { get; set; } = [];
        public int[] Reputation { get; set; } = [];
        public Relation?[] Relations { get; set; } = [];
    }

    public class Relation
    {
        public int Summary
        {
            get
            {
                var status = 0;
                if (Contact) status |= 1;
                if (CeaseFire) status |= 2;
                if (Peace) status |= 4;
                if (Alliance) status |= 8;
                if (Vendetta) status |= 16;
                if (Embassy) status |= 32;
                if (War) status |= 64;
                return status;
            }
        }

        public void UpdateFrom(int value)
        {
            Contact = (value & 1) != 0;
            CeaseFire = (value & 2) != 0;
            Peace = (value & 4) != 0;
            Alliance = (value & 8) != 0;
            Vendetta = (value & 16) != 0;
            Embassy = (value & 32) != 0;
            War = (value & 64) != 0;
        }

        public bool War { get; set; }

        public bool Embassy { get; set; }

        public bool Vendetta { get; set; }

        public bool Alliance { get; set; }

        public bool Peace { get; set; }

        public bool CeaseFire { get; set; }

        public bool Contact { get; set; }
    }
}
