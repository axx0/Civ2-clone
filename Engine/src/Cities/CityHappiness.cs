using System;
using System.Collections.Generic;
using System.Linq;
using Model.Constants;
using Model.Core;
using Model.Core.Cities;

namespace Civ2engine;

/// <summary>
/// Works out the moods of the citizens of a city from the game state, see <see cref="Happiness"/>.
/// The values of buildings and wonders come from the <see cref="HappinessEffect"/>s the rules scripts define.
/// </summary>
public static class CityHappiness
{
    /// <summary>The map area from which cities count as being on a large map</summary>
    private const int LargeMapArea = 6000;

    public static CityMoods GetMoods(this City city, IGame game) => Happiness.Calculate(city.GetHappinessInput(game));

    public static HappinessInput GetHappinessInput(this City city, IGame game)
    {
        var owner = city.Owner;
        var rules = game.Rules;

        var activeWonders = GetActiveWonders(owner).ToList();

        var (buildingContent, buildingHappy) = GetBuildingEffects(city, owner, rules, activeWonders);

        var wonderHappy = 0;
        var wonderContent = 0;
        var shakespeare = false;
        foreach (var (wonder, host) in activeWonders)
        {
            foreach (var effect in wonder.HappinessEffects)
            {
                if (!Applies(effect, owner) || !(effect.AllCities || host == city)) continue;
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
            // Units outside the borders (Republic, Democracy) are not worked out yet
            UnhappyFromUnitsAbroad = 0,
            MartialLawUnits = city.Location?.UnitsHere.Count(u => u.Owner == owner && u.AttackBase > 0) ?? 0,
            WonderHappy = wonderHappy,
            ShakespearesTheatre = shakespeare,
            BachContent = wonderContent
        };
    }

    /// <summary>
    /// The wonders of the owner's cities that haven't become obsolete, with the city that has each.
    /// </summary>
    private static IEnumerable<(Improvement wonder, City host)> GetActiveWonders(Civilization owner)
    {
        foreach (var host in owner.Cities)
        {
            foreach (var improvement in host.Improvements.Where(i => i.IsWonder))
            {
                if (improvement.ExpiresAt >= 0 && Knows(owner, improvement.ExpiresAt)) continue;
                yield return (improvement, host);
            }
        }
    }

    /// <summary>
    /// Content and happy citizens from the buildings of the city (and those a wonder gives every city).
    /// Each building's value is never below 0 and is doubled by wonders like the Oracle.
    /// </summary>
    private static (int content, int happy) GetBuildingEffects(City city, Civilization owner,
        Model.Core.GameRules.Rules rules, List<(Improvement wonder, City host)> activeWonders)
    {
        var buildings = city.Improvements.Where(i => !i.IsWonder).ToList();
        foreach (var (wonder, _) in activeWonders)
        {
            foreach (var effect in wonder.HappinessEffects)
            {
                if (effect.Provides < 0 || effect.Provides >= rules.Improvements.Length || !Applies(effect, owner)) continue;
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
            if (buildingContent > 0 && activeWonders.Any(w => w.wonder.HappinessEffects.Any(e => e.Doubles == index && Applies(e, owner))))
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
