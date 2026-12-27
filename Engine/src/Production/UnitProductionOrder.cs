using System.Linq;
using Civ2engine.Enums;
using Model;
using Model.Constants;
using Model.Controls;
using Model.Core.Cities;
using Model.Core.GameRules;
using Model.Core.Production;
using Model.Core.Units;
using Model.Images;

namespace Civ2engine.Production
{
    public class UnitProductionOrder(UnitDefinition unitDefinition, int index) : ProductionOrder(unitDefinition.Cost,
        ItemType.Unit,
        index, unitDefinition.Prereq, unitDefinition.CivCanBuild, unitDefinition.Until)
    {
        public override string Title => unitDefinition.Name;

        public UnitDefinition UnitDefinition => unitDefinition;

        public override bool CompleteProduction(City city, Rules rules)
        {
            if (unitDefinition.AIrole == AiRoleType.Settle && city.Size == 1)
            {
                return false;
            }

            var veteran = city.Improvements.Any(i => !i.IsObsolete &&
                i.Effects.ContainsKey(Effects.Veteran) &&
                i.Effects[Effects.Veteran] == (int)unitDefinition.Domain) ||
                city.Owner.WonderMakesVeterans((int)unitDefinition.Domain);

            var unit = new Unit
            {
                Id = city.Owner.Units.Any() ? city.Owner.Units.Max(u => u.Id) + 1 : 0,
                X = city.X,
                Y = city.Y,
                HomeCity = city,
                CurrentLocation = city.Location,
                Owner = city.Owner,
                TypeDefinition = unitDefinition,
                Veteran = veteran,
                Order = (int)OrderType.NoOrders
            };
            if (unitDefinition.AIrole == AiRoleType.Settle)
            {
                city.Size -= 1;
            }

            var government = rules.Governments[city.Owner.Government];
            if (!unit.FreeSupport(government.UnitTypesAlwaysFree))
            {
                city.SetUnitSupport(government);
            }

            return true;
        }

        public override IImageSource? GetIcon(IUserInterface activeInterface)
        {
            return activeInterface.UnitImages.Units[unitDefinition.Type].Image;
        }

        public override bool IsValidBuild(City city)
        {
            return (unitDefinition.Domain != UnitGas.Sea || city.IsNextToOcean()) && AllowedUnderGovernment(city.Owner);
        }

        /// <summary>
        /// Some units can only be built under one government (Fanatics: Fundamentalism), see <c>units.lua</c>
        /// </summary>
        private bool AllowedUnderGovernment(Model.Core.Civilization owner) =>
            !unitDefinition.Effects.TryGetValue(Civ2engine.Units.UnitEffect.RequiresGovernment, out var government) ||
            owner.Government == government;

        public override string GetDescription()
        {
            return unitDefinition.Name;
        }

        public override ListboxGroup GetBuildListEntry(IUserInterface active, City city, int index, int shieldRows, int shieldsProgress)
        {
            return new ListboxGroup
            {
                Elements = [ new() { Icon = GetIcon(active), Width = 2 * 36 + 2, ScaleIcon = 0.75f, Xoffset = 36 * (index % 2) },
                             new() { Text = unitDefinition.Name, Width = 200, Xoffset = 2 * 36 + 2 },
                             new() { Text = $"({city.TurnsToComplete(unitDefinition.Cost, shieldRows, shieldsProgress)} Turns, ADM: " +
                             $"{unitDefinition.Attack}/{unitDefinition.Defense}/{unitDefinition.Move / 3} " +
                             $"HP: {unitDefinition.Hitp / 10}/{unitDefinition.Firepwr})", HorizontalAlignment = HorizontalAlignment.Right } ],
                Height = 24,
            };
        }
    }
}