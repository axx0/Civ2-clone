using System;
using System.Linq;
using Civ2engine.Enums;
using Model.Constants;
using Model.Core;
using Model.Core.Mapping;
using Model.Core.Units;

namespace Civ2engine.UnitActions
{
    /// <summary>
    /// Repairs damaged units at the start of their owner's turn.
    /// </summary>
    internal static class UnitRepair
    {
        private const int RestPercent = 10;
        private const int CityOrFortressPercent = 20;
        private const int NearCityPercent = 10;
        private const int NearCityWithBarracksPercent = 20;
        private const int NearCityDistance = 3;

        /// <summary>
        /// Heals every living unit of the civilization that rested during the turn that just ended,
        /// then clears the "acted" flag for the new turn.
        /// </summary>
        public static void RepairUnits(Civilization civ)
        {
            foreach (var unit in civ.Units.Where(u => !u.Dead))
            {
                if (unit.HitPointsLost > 0 && !unit.ActedThisTurn && IsResting(unit))
                {
                    Repair(unit, civ);

                    // A sleeping unit that is fully healed becomes active again
                    if (unit.HitPointsLost == 0 && unit.Order == (int)OrderType.Sleep)
                    {
                        unit.Order = (int)OrderType.NoOrders;
                    }
                }

                unit.ActedThisTurn = false;
            }
        }

        private static bool IsResting(Unit unit)
        {
            // Skipping the turn, fortifying and sleeping all count as resting.
            // Terraforming, go-to and similar orders are actions.
            return unit.Order is (int)OrderType.NoOrders or (int)OrderType.Fortify or (int)OrderType.Fortified
                or (int)OrderType.Sleep or (int)OrderType.SkipTurn;
        }

        // TODO: ground units entering an allied city immediately end their turn and recover 10% of their
        // health (20% with Barracks), on top of the normal repair at turn end. Needs diplomacy/alliances.
        private static void Repair(Unit unit, Civilization civ)
        {
            var tile = unit.CurrentLocation;
            var city = tile.CityHere;

            // Full repair: facility in the city, or an air unit on an airbase
            if (city != null && city.Owner == civ)
            {
                var facility = unit.Domain switch
                {
                    UnitGas.Ground => ImprovementType.Barracks,
                    UnitGas.Sea => ImprovementType.PortFacil,
                    UnitGas.Air => ImprovementType.Airport,
                    _ => ImprovementType.Nothing
                };
                if (facility != ImprovementType.Nothing && city.ImprovementExists((int)facility))
                {
                    unit.HitPointsLost = 0;
                    return;
                }
            }

            if (unit.Domain == UnitGas.Air &&
                tile.EffectsList.Any(e => e.Target == ImprovementConstants.Airbase))
            {
                unit.HitPointsLost = 0;
                return;
            }

            var percent = RestPercent;
            if (city != null || (unit.Domain == UnitGas.Ground &&
                                 tile.Improvements.Any(i => i.Improvement == ImprovementTypes.Fortress)))
            {
                percent += CityOrFortressPercent;
            }

            // Ground units outside a city also heal faster close to one of their own cities
            if (unit.Domain == UnitGas.Ground && city == null)
            {
                var bonus = 0;
                foreach (var ownCity in civ.Cities)
                {
                    if (ownCity.Location.Map != tile.Map || TileDistance(ownCity.Location, tile) > NearCityDistance)
                    {
                        continue;
                    }

                    bonus = Math.Max(bonus,
                        ownCity.ImprovementExists((int)ImprovementType.Barracks)
                            ? NearCityWithBarracksPercent
                            : NearCityPercent);
                }

                percent += bonus;
            }

            var heal = Math.Max(1, (unit.HitpointsBase * percent + 99) / 100);
            unit.HitPointsLost = Math.Max(0, unit.HitPointsLost - heal);
        }

        /// <summary>
        /// Distance in moves between two tiles (diagonal steps count as one)
        /// </summary>
        private static int TileDistance(Tile a, Tile b)
        {
            var map = a.Map;
            var xA = 2 * a.X + a.Y % 2;
            var xB = 2 * b.X + b.Y % 2;
            var dx = Math.Abs(xA - xB);
            if (!map.Flat)
            {
                dx = Math.Min(dx, map.XDimMax - dx);
            }

            var dy = Math.Abs(a.Y - b.Y);
            return Math.Max(dy, (dx + dy) / 2);
        }
    }
}
