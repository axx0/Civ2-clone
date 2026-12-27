using Civ2engine.MapObjects;
using Model;
using Model.Constants;
using Model.Controls;
using Model.Images;
using System.Linq;
using Model.Core.Cities;
using Model.Core.GameRules;
using Model.Core.Production;

namespace Civ2engine.Production
{
    public class BuildingProductionOrder : ProductionOrder
    {
        private readonly int _firstWonderIndex;

        public BuildingProductionOrder(Improvement imp, int i, int firstWonderIndex) : base(imp.Cost, ItemType.Building, i+1, imp.Prerequisite)
        {
            _firstWonderIndex = firstWonderIndex;
            Improvement = imp;
        }

        public Improvement Improvement { get; }

        public override string Title => Improvement.Name;

        public override bool CompleteProduction(City city, Rules rules)
        {
            if (!IsValidBuild(city)) return false;
            // Capitalization is never built: it turns the shields into gold every turn (see GameTurn)
            if (Improvement.Effects.ContainsKey(Effects.ShieldsToGold)) return false;
            if (Improvement.Effects.ContainsKey(Effects.Unique))
            {
                foreach (var previousCity in city.Owner.Cities.Where(c => c.ImprovementExists(Improvement.Type)))
                {
                    previousCity.SellImprovement(Improvement);
                }
            }

            city.AddImprovement(Improvement);
            return true;

        }

        public override IImageSource? GetIcon(IUserInterface activeInterface)
        {
            return Improvement.Icon ?? activeInterface.GetImprovementImage(Improvement, _firstWonderIndex);
        }

        public override bool IsValidBuild(City city)
        {
            if (!city.ImprovementExists(Improvement.Type))
            {
                //Ocean improvements can't be built inland
                if (!city.IsNextToOcean() && Improvement.Effects.ContainsKey(Effects.OceanRequired))
                {
                    return false;
                }

                // Buildings the city needs first (Bank: Marketplace): one of each group of alternatives
                if (Improvement.RequiredImprovements.Any(group => !group.Any(type => city.ImprovementExists(type))))
                {
                    return false;
                }

                // Terrain the city radius needs (Hydro Plant)
                if (Improvement.RequiredTerrain.Count > 0 &&
                    !city.Location.CityRadius().Any(t => t != null && Improvement.RequiredTerrain.Contains((int)t.Type)))
                {
                    return false;
                }

                return true;
            }
            return false;
        }

        public override string GetDescription()
        {
            return Improvement.Name;
        }

        public override ListboxGroup GetBuildListEntry(IUserInterface active, City city, int index, int shieldRows, int shieldsProgress)
        {
            return new ListboxGroup
            {
                Elements = [ new() { Icon = GetIcon(active), Width = 2 * 36 + 2, Xoffset = 36 * (index % 2) },
                             new() { Text = Improvement.Name, Width = 250, Xoffset = 2 * 36 + 2 },
                             new() { Text = Improvement.Effects.ContainsKey(Effects.ShieldsToGold)
                                     ? ""
                                     : $"({city.TurnsToComplete(Improvement.Cost, shieldRows, shieldsProgress)} Turns)", 
                                 HorizontalAlignment = HorizontalAlignment.Right } ],
                Height = 24,
            };
        }
    }
}