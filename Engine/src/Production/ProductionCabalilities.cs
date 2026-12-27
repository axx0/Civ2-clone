using System.Collections.Generic;
using System.Linq;
using Civ2engine.Advances;
using Model.Constants;
using Model.Core;
using Model.Core.Advances;
using Model.Core.Cities;
using Model.Core.Production;

namespace Civ2engine.Production
{
    public static class ProductionPossibilities
    {
        private static List<IProductionOrder>[] _availableProducts;

        /// <summary>
        /// Position of each item in the rules (units, then improvements and wonders, as in rules.txt)
        /// </summary>
        private static Dictionary<IProductionOrder, int> _rulesOrder = new();

        // Wonders can be built once per game: the cities and advances of these civilizations and the destroyed wonders tell which can't be built
        private static List<Civilization> _civilizations = [];
        private static ISet<int> _destroyedWonders = new HashSet<int>();

        public static void InitializeProductionLists(IEnumerable<Civilization> civs, IProductionOrder[] possibleOrders,
            ISet<int>? destroyedWonders = null)
        {
            _civilizations = civs.ToList();
            _destroyedWonders = destroyedWonders ?? new HashSet<int>();
            _rulesOrder = possibleOrders.Select((o, index) => (o, index)).ToDictionary(p => p.o, p => p.index);

            var orders = possibleOrders
                .Where(o => o.RequiredTech != AdvancesConstants.No && o.ExpiresTech != AdvancesConstants.No).ToList();

            _availableProducts = civs.Select(c =>
                    orders.Where(o =>
                        (o.ExpiresTech == AdvancesConstants.Nil || (o.ExpiresTech < c.Advances.Length && !c.Advances[o.ExpiresTech])) &&
                        (o.RequiredTech == AdvancesConstants.Nil || (o.RequiredTech < c.Advances.Length && c.Advances[o.RequiredTech]))).ToList())
                .ToArray();
        }

        public static void AddItems(int targetCiv, IEnumerable<IProductionOrder> items)
        {
            // New items go to their place in the rules order, not to the end of the list
            var list = _availableProducts[targetCiv];
            list.AddRange(items.Where(i => !list.Contains(i)));
            list.Sort((a, b) => _rulesOrder.GetValueOrDefault(a, int.MaxValue)
                .CompareTo(_rulesOrder.GetValueOrDefault(b, int.MaxValue)));
        }
        
        public static void RemoveItems(int targetCiv, IEnumerable<IProductionOrder> items)
        {
            var itemList = items.ToList();
            if (itemList.Count > 0)
            {
                _availableProducts[targetCiv].RemoveAll(i => itemList.Contains(i));
            }
        }

        public static bool ProductionValid(City city)
        {
            return _availableProducts[city.OwnerId].Contains(city.ItemInProduction) && city.ItemInProduction.IsValidBuild(city) &&
                   !IsWonderUnavailable(city.ItemInProduction) && !IsUnitDisabled(city.ItemInProduction, city.Owner) &&
                   !IsProvidedByWonder(city.ItemInProduction, WonderFunctions.ProvidedImprovementTypes(_civilizations, city));
        }

        public static IProductionOrder? AutoNext(City city)
        {
            return _availableProducts[city.OwnerId]
                .Where(p => p.RequiredTech == city.ItemInProduction.ExpiresTech && p.Type == city.ItemInProduction.Type)
                .MinBy(p => p.Cost);
        }

        public static Improvement? FindByEffect(int targetCiv, Effects effect)
        {
            return _availableProducts[targetCiv].OfType<BuildingProductionOrder>()
                .Where(p => p.Improvement.Effects.ContainsKey(effect)).Select(o => o.Improvement).FirstOrDefault();
        }

        public static IList<IProductionOrder> GetAllowedProductionOrders(City thisCity)
        {
            // A building that a wonder provides (a granary with the Pyramids) can't be built
            var provided = WonderFunctions.ProvidedImprovementTypes(_civilizations, thisCity);
            return _availableProducts[thisCity.OwnerId]
                .Where(i => i.IsValidBuild(thisCity) && !IsWonderUnavailable(i) && !IsUnitDisabled(i, thisCity.Owner) &&
                            !IsProvidedByWonder(i, provided)).ToList();
        }

        private static bool IsProvidedByWonder(IProductionOrder order, HashSet<int> provided) =>
            order is BuildingProductionOrder building && provided.Contains(building.Improvement.Type);

        /// <summary>
        /// A unit that a wonder enables (Nuclear Msl. with the Manhattan Project) can't be built until that wonder has been built
        /// (also if it was destroyed later) and the builder knows its advance
        /// </summary>
        // TODO: the Apollo Program also allows all civilizations to build spaceship parts (needs the spaceship mechanics)
        private static bool IsUnitDisabled(IProductionOrder order, Civilization owner) =>
            order is UnitProductionOrder unit &&
            !WonderFunctions.IsUnitEnabled(_civilizations, _destroyedWonders,
                _rulesOrder.Keys.OfType<BuildingProductionOrder>().Select(o => o.Improvement).Where(i => i.IsWonder),
                owner, unit.UnitDefinition.Type);

        /// <summary>
        /// A wonder that was destroyed, is obsolete or is already built somewhere can't be built
        /// </summary>
        private static bool IsWonderUnavailable(IProductionOrder order) =>
            order is BuildingProductionOrder { Improvement.IsWonder: true } building &&
            !WonderFunctions.IsWonderAvailable(_civilizations, _destroyedWonders, building.Improvement);
    }
}