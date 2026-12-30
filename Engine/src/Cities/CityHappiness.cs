using System;
using System.Collections.Generic;
using System.Linq;
using Civ2engine.Enums;
using Model.Constants;
using UnitEffect = Civ2engine.Units.UnitEffect;
using Model.Core;
using Civ2engine.MapObjects;
using Model.Core.Cities;
using Model.Core.Mapping;
using Model.Core.Units;

namespace Civ2engine;

/// <summary>
/// Works out the moods of the citizens of a city from the game state, see <see cref="Happiness"/>.
/// The values of buildings and wonders come from the <see cref="HappinessEffect"/>s the rules scripts define.
/// </summary>
public static class CityHappiness
{
    /// <summary>The map area from which cities count as being on a large map</summary>
    private const int LargeMapArea = 6000;

    /// <summary>A fortress this many squares or less from a city of its owner counts as home for units</summary>
    private const int FortressNearCity = 3;

    public static CityMoods GetMoods(this City city, IGame game) => Happiness.Calculate(city.GetHappinessInput(game));

    public static HappinessInput GetHappinessInput(this City city, IGame game)
    {
        var owner = city.Owner;
        var rules = game.Rules;

        var activeWonders = game.GetActiveWonders();

        var (buildingContent, buildingHappy) = GetBuildingEffects(city, owner, rules, activeWonders);

        var wonderHappy = 0;
        var wonderContent = 0;
        var shakespeare = false;
        foreach (var (wonder, host) in activeWonders)
        {
            foreach (var effect in wonder.HappinessEffects)
            {
                if (!Applies(effect, owner) || !effect.Scope.Reaches(host, city)) continue;
                switch (effect.Effect)
                {
                    case Effects.HappyFace: wonderHappy += effect.Value; break;
                    case Effects.ContentFace when effect.Doubles < 0 && effect.Provides < 0: wonderContent += effect.Value; break;
                    case Effects.NoUnhappy: shakespeare = true; break;
                }
            }
        }

        var cities = owner.Cities;
        return new HappinessInput
        {
            Size = city.Size,
            Specialists = city.SpecialistCount(),
            DifficultyLevel = game.DifficultyLevel,
            CitySizeFirstUnhappyChieftain = rules.Cosmic.CitySizeUnhappyChieftain,
            RiotFactor = rules.Cosmic.RiotFactor,
            LargeMap = game.Maps.Sum(m => m.Tile.GetLength(0) * m.Tile.GetLength(1)) >= LargeMapArea,
            Government = (HappinessGovernment)Math.Clamp(owner.Government, 0, (int)HappinessGovernment.Democracy),
            NumberOfCities = cities.Count,
            CityIndex = Math.Max(0, cities.ToList().IndexOf(city)),
            Luxury = city.GetLuxury(),
            BuildingContent = buildingContent,
            BuildingHappy = buildingHappy,
            UnhappyFromUnitsAbroad = GetUnhappyFromUnitsAbroad(city, owner),
            MartialLawUnits = city.Location?.UnitsHere.Count(u => u.Owner == owner && u.AttackBase > 0) ?? 0,
            // From governments.lua (not set without the rules of the governments: the defaults of Happiness)
            MartialLawPerUnit = owner.GovernmentEffectOrNull(GovernmentEffects.MartialLawPerUnit),
            MartialLawMaxUnits = owner.GovernmentEffectOrNull(GovernmentEffects.MartialLawMaxUnits),
            WonderHappy = wonderHappy,
            ShakespearesTheatre = shakespeare,
            BachContent = wonderContent
        };
    }

    /// <summary>
    /// Republic and Democracy: citizens made unhappy by the military units of the city that are not in a friendly city or in a
    /// fortress near one. The numbers come from governments.lua (UnhappyPerUnitAbroad, FreeUnitsAbroad, PoliceRelief).
    /// </summary>
    // TODO: units in a city or fortress of an ally count as being at home too (needs alliances)
    // TODO: the wiki says "Diplomacy and Trade nullify upkeep, including war weariness" (Happiness (Civ2)), it is not clear what that means
    private static int GetUnhappyFromUnitsAbroad(City city, Civilization owner)
    {
        var perUnit = owner.GovernmentEffect(GovernmentEffects.UnhappyPerUnitAbroad);
        if (perUnit <= 0) return 0;

        var abroad = owner.Units.Count(u => !u.Dead && u.HomeCity == city && u.AttackBase > 0 &&
                                                !u.TypeDefinition.Effects.ContainsKey(UnitEffect.NoWarUnhappiness) && IsAbroad(u, owner));
        var unhappy = Math.Max(0, abroad - owner.GovernmentEffect(GovernmentEffects.FreeUnitsAbroad)) * perUnit;

        if (unhappy > 0 && city.ImprovementsWithProvided().Any(i => i.Effects.ContainsKey(Effects.ReducesUnitUnhappiness)))
        {
            unhappy = Math.Max(0, unhappy - owner.GovernmentEffect(GovernmentEffects.PoliceRelief));
        }

        return unhappy;
    }

    /// <summary>Not in a city of its owner, nor in a fortress within 3 squares of one</summary>
    private static bool IsAbroad(Unit unit, Civilization owner)
    {
        var tile = unit.CurrentLocation;
        if (tile == null) return false;
        // Air units cause unhappiness even in a city (the ones that cause none have the NoWarUnhappiness effect)
        if (unit.Domain == UnitGas.Air) return true;
        if (tile.CityHere != null && tile.CityHere.Owner == owner) return false;
        return !(tile.Improvements.Any(i => i.Improvement == ImprovementTypes.Fortress) &&
                 owner.Cities.Any(c => c.Location != null && Utilities.SquaresBetween(c.Location, tile) <= FortressNearCity));
    }

    /// <summary>
    /// Content and happy citizens from the buildings of the city (and those a wonder gives every city).
    /// Each building's value is never below 0 and is doubled by wonders like the Oracle.
    /// </summary>
    private static (int content, int happy) GetBuildingEffects(City city, Civilization owner,
        Model.Core.GameRules.Rules rules, List<(Improvement Wonder, City Host)> activeWonders)
    {
        var buildings = city.Improvements.Where(i => !i.IsWonder).ToList();
        foreach (var (wonder, host) in activeWonders)
        {
            foreach (var effect in wonder.HappinessEffects)
            {
                if (effect.Provides < 0 || effect.Provides >= rules.Improvements.Length || !Applies(effect, owner) ||
                    !effect.Scope.Reaches(host, city)) continue;
                var provided = rules.Improvements[effect.Provides];
                if (!buildings.Contains(provided)) buildings.Add(provided);
            }
        }

        var content = 0;
        var happy = 0;
        foreach (var building in buildings)
        {
            var index = Array.IndexOf(rules.Improvements, building);
            var buildingContent = SumEffects(building, Effects.ContentFace, owner);
            if (buildingContent > 0 && activeWonders.Any(w => w.Wonder.HappinessEffects.Any(e => e.Doubles == index && Applies(e, owner) && e.Scope.Reaches(w.Host, city))))
            {
                buildingContent *= 2;
            }

            content += buildingContent;
            happy += SumEffects(building, Effects.HappyFace, owner);
        }

        return (content, happy);
    }

    private static int SumEffects(Improvement improvement, Effects type, Civilization owner) =>
        Math.Max(0, improvement.HappinessEffects.Where(e => e.Effect == type && Applies(e, owner)).Sum(e => e.Value));

    private static bool Applies(HappinessEffect effect, Civilization owner) =>
        (effect.Tech < 0 || Knows(owner, effect.Tech)) &&
        (effect.Government < 0 || owner.Government == effect.Government);

    private static bool Knows(Civilization owner, int advance) =>
        owner.Advances != null && advance < owner.Advances.Length && owner.Advances[advance];
}
