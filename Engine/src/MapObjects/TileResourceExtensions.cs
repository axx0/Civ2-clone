using System;
using System.Linq;
using Civ2engine.Terrains;
using Model.Core;
using Model.Core.Mapping;

namespace Civ2engine.MapObjects;

public static class TileResourceExtensions
{
    public static int GetFood(this Tile tile, bool lowOrganisation)
        {
            decimal food = tile.EffectiveTerrain.Food;

            var foodEffects = tile.EffectsList.Where(e => e.Target == ImprovementConstants.Food).ToList();

            food += foodEffects.Where(e => e.Action == ImprovementActions.Add).Sum(e => e.Value);

            // City centre counts as irrigated (automatically, or with irrigation built) unless a mine is on it
            var cityIrrigable = tile.CityHere != null && tile.Terrain.CanIrrigate == -1 &&
                !tile.Improvements.Any(i => i.Improvement == ImprovementTypes.Mining);

            var cityImprovements = (tile.WorkedBy ?? tile.CityHere)?.Improvements.Where(i => !i.IsObsolete).SelectMany(ci =>
                ci.TerrainEffects?.Where(ef =>ef.Resource == ImprovementConstants.Food &&
                    (!ef.Terrain.HasValue || ef.Terrain.Value == (int)tile.Terrain.Type ) && 
                    (!ef.Improvement.HasValue 
                     || tile.Improvements.Any(i => i.Improvement == ef.Improvement && i.Level >= ef.Level)
                     || (cityIrrigable && ef.Improvement == ImprovementTypes.Irrigation && ef.Level <= 1))
                    ) ?? Array.Empty<CityTerrainEffect>())?? Array.Empty<CityTerrainEffect>();
            // Multipliers (Supermarket) are applied last, to the whole food of the tile
            var cityFoodEffects = cityImprovements.OrderBy(i=>i.Action).ToList();
            foreach (var cityTerrainEffect in cityFoodEffects.Where(e => e.Action != CityTerrainEffect.Multiply))
            {
                switch (cityTerrainEffect.Action)
                {
                    case CityTerrainEffect.Add:
                        food += cityTerrainEffect.Value;
                        break;
                    case CityTerrainEffect.AddExtra:
                        if (food > 0)
                        {
                            food += cityTerrainEffect.Value;
                        }
                        break;
                }
            }
            
            // Automatic irrigation bonus on the city centre, unless irrigation is already built there (its bonus is already counted)
            if (cityIrrigable && !tile.Improvements.Any(i => i.Improvement == ImprovementTypes.Irrigation))
            {
                food += tile.Terrain.IrrigationBonus;
            }

            // A mountain city centre produces one food
            if (tile.CityHere != null && tile.Type == TerrainType.Mountains && food < 1)
            {
                food += 1;
            }

            // The multipliers of the city improvements (Supermarket: +50% on farmland) work on the food including the city centre bonuses; fractions are lost at the end
            foreach (var cityTerrainEffect in cityFoodEffects.Where(e => e.Action == CityTerrainEffect.Multiply))
            {
                food *= cityTerrainEffect.Value / 100m;
            }
            if (food > 0)
            {
                var multiplier = foodEffects.Where(e => e.Action == ImprovementActions.Multiply)
                    .Sum(e => e.Value);
                if (multiplier != 0)
                {
                    food += food * (multiplier / 100m);
                }
            }

            if (lowOrganisation && food >= 3)
            {
                food -= 1;
            }

            return (int)food;
        }

        public static int GetTrade(this Tile tile,int organizationLevel)
        {
            decimal trade = tile.EffectiveTerrain.Trade;

            if (tile.River)
            {
                trade += tile.Terrain.RoadBonus;
            }
            // City centre on desert, plains or grassland gets the road trade automatically, unless a road is already there
            else if (tile.CityHere != null && (tile.Type is TerrainType.Desert or TerrainType.Plains or TerrainType.Grassland) &&
                     !tile.Improvements.Any(i => i.Improvement == ImprovementTypes.Road))
            {
                trade += tile.Terrain.RoadBonus;
            }

            var tradeEffects = tile.EffectsList.Where(e => e.Target == ImprovementConstants.Trade).ToList();

            trade += tradeEffects.Where(e => e.Action == ImprovementActions.Add).Sum(e => e.Value);

            // City improvements and wonders can add trade to the tiles the city works (e.g. Colossus: +1 where there already is trade)
            var cityTradeEffects = (tile.WorkedBy ?? tile.CityHere)?.Improvements.Where(i => !i.IsObsolete).SelectMany(ci =>
                ci.TerrainEffects?.Where(ef => ef.Resource == ImprovementConstants.Trade &&
                    (!ef.Terrain.HasValue || ef.Terrain.Value == (int)tile.Terrain.Type) &&
                    (!ef.Improvement.HasValue
                     || tile.Improvements.Any(i => i.Improvement == ef.Improvement && i.Level >= ef.Level)
                     // TODO: check in the original: the city centre counts as having a road (Superhighways)
                     || (tile.CityHere != null && ef.Improvement == ImprovementTypes.Road))
                    ) ?? Array.Empty<CityTerrainEffect>()) ?? Array.Empty<CityTerrainEffect>();
            // Multipliers (Superhighways) are applied after the other bonuses, see below
            var cityTradeList = cityTradeEffects.OrderBy(i => i.Action).ToList();
            foreach (var cityTerrainEffect in cityTradeList.Where(e => e.Action != CityTerrainEffect.Multiply))
            {
                switch (cityTerrainEffect.Action)
                {
                    case CityTerrainEffect.Add:
                        trade += cityTerrainEffect.Value;
                        break;
                    case CityTerrainEffect.AddExtra:
                        if (trade > 0)
                        {
                            trade += cityTerrainEffect.Value;
                        }
                        break;
                }
            }
            if (organizationLevel > 1 && trade > 0)
            {
                trade += 1;
            }

            // Multipliers of city improvements (Superhighways: +50% on tiles with a road or railroad), each tile rounded down at the end
            // TODO: check in the original whether this is applied after (as here) or before the +1 trade bonus of the celebrating
            // Republic/Democracy, and after the Colossus
            foreach (var cityTerrainEffect in cityTradeList.Where(e => e.Action == CityTerrainEffect.Multiply))
            {
                trade *= cityTerrainEffect.Value / 100m;
            }

            if (trade > 0)
            {
                var multiplier = tradeEffects.Where(e => e.Action == ImprovementActions.Multiply)
                    .Sum(e => e.Value);
                if (multiplier != 0)
                {
                    trade += trade * (multiplier / 100m);
                }
            }

            if (organizationLevel == 0 && trade >= 3)
            {
                trade -= 1;
            }

            return (int)trade;
        }

        public static int GetShields(this Tile tile, bool lowOrganization)
        {
            decimal shields = tile.Type == TerrainType.Grassland && !tile.HasShield ? 0 :  tile.EffectiveTerrain.Shields;

            var productionEffects = tile.EffectsList.Where(e => e.Target == ImprovementConstants.Shields).ToList();

            if (productionEffects.Count > 0)
            {
                shields += productionEffects.Where(e => e.Action == ImprovementActions.Add).Sum(e => e.Value);
                if (shields > 0)
                {
                    var multiplier = productionEffects.Where(e => e.Action == ImprovementActions.Multiply)
                        .Sum(e => e.Value);
                    if (multiplier != 0)
                    {
                        shields += shields * (multiplier / 100m);
                    }
                }
            }

            // City improvements can add shields to the tiles the city works (e.g. Offshore Platform on ocean)
            var cityImprovements = (tile.WorkedBy ?? tile.CityHere)?.Improvements.Where(i => !i.IsObsolete).SelectMany(ci =>
                ci.TerrainEffects?.Where(ef => ef.Resource == ImprovementConstants.Shields &&
                    (!ef.Terrain.HasValue || ef.Terrain.Value == (int)tile.Terrain.Type) &&
                    (!ef.Improvement.HasValue
                     || tile.Improvements.Any(i => i.Improvement == ef.Improvement && i.Level >= ef.Level))
                    ) ?? Array.Empty<CityTerrainEffect>()) ?? Array.Empty<CityTerrainEffect>();
            foreach (var cityTerrainEffect in cityImprovements.OrderBy(i => i.Action))
            {
                switch (cityTerrainEffect.Action)
                {
                    case CityTerrainEffect.Add:
                        shields += cityTerrainEffect.Value;
                        break;
                    case CityTerrainEffect.AddExtra:
                        if (shields > 0)
                        {
                            shields += cityTerrainEffect.Value;
                        }
                        break;
                    case CityTerrainEffect.Multiply:
                        shields *= cityTerrainEffect.Value / 100m;
                        break;
                }
            }

            // A city centre always produces at least one shield
            if (tile.CityHere != null && shields < 1)
            {
                shields = 1;
            }

            if (lowOrganization && shields >= 3)
            {
                shields -= 1;
            }

            return (int)shields;
        }

}