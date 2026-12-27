using System;
using System.Collections.Generic;
using System.Linq;
using Civ2engine.MapObjects;
using Model.Constants;
using Model.Core;
using Model.Core.Advances;
using Model.Core.Cities;
using Model.Core.Mapping;
using Model.Core.Units;

namespace Civ2engine
{
    /// <summary>
    /// Wonders can be built once per game. Where a wonder is built is recorded by the city that has it
    /// (<see cref="City.OrderedImprovements"/>), the only extra fact kept is which wonders were destroyed.
    /// </summary>
    public static class WonderFunctions
    {
        /// <summary>
        /// A wonder can't be built when it was destroyed, when it is obsolete or when a city of any civilization already has it.
        /// </summary>
        public static bool IsWonderAvailable(IEnumerable<Civilization> civilizations, ISet<int> destroyedWonders,
            Improvement wonder)
        {
            var civs = civilizations as IList<Civilization> ?? civilizations.ToList();
            return !destroyedWonders.Contains(wonder.Type) && !IsObsolete(civs, wonder) &&
                   !civs.Any(civ => civ.Cities.Any(city => city.ImprovementExists(wonder.Type)));
        }

        /// <summary>
        /// A wonder has been built if a city has it or it was destroyed later (effects that are permanent stay then).
        /// </summary>
        public static bool IsWonderBuilt(this IGame game, Improvement wonder) =>
            game.DestroyedWonders.Contains(wonder.Type) || game.AllCities.Any(city => city.ImprovementExists(wonder.Type));

        /// <summary>
        /// The Apollo Program (<see cref="Effects.RevealsMap"/>) has been built: every civilization sees all the cities of the world.
        /// </summary>
        public static bool IsMapRevealedByWonder(this IGame game) =>
            game.Rules.Improvements.Any(i => i.IsWonder && i.Effects.ContainsKey(Effects.RevealsMap) && game.IsWonderBuilt(i));

        /// <summary>
        /// Every civilization gets the whole map as it is now: terrain, cities and terrain improvements (not units),
        /// replacing what it knew. Then the players are told.
        /// </summary>
        public static void RevealMapToAll(this IGame game, Improvement wonder)
        {
            foreach (var map in game.Maps)
            {
                foreach (var tile in map.Tile)
                {
                    if (tile == null) continue;
                    foreach (var civ in game.AllCivilizations)
                    {
                        tile.UpdatePlayer(civ.Id);
                    }
                }
            }

            foreach (var player in game.Players)
            {
                player?.MapRevealedByWonder(wonder);
            }
        }

        /// <summary>
        /// With the Apollo Program built the cities on the tiles are updated for every civilization, also where it doesn't see
        /// the tile (size, owner, founded, destroyed or captured cities). TODO: check how this works in the original game.
        /// </summary>
        public static void UpdateCityKnowledge(this IGame game, IEnumerable<Tile> tiles)
        {
            if (!game.IsMapRevealedByWonder()) return;
            var changed = tiles.Where(t => t.CityHere != null || (t.PlayerKnowledge?.Any(k => k?.CityHere != null) ?? false)).ToList();
            if (changed.Count == 0) return;
            foreach (var tile in changed)
            {
                foreach (var civ in game.AllCivilizations)
                {
                    tile.UpdateCityKnowledge(civ.Id);
                }
            }

            foreach (var player in game.Players)
            {
                player?.MapChanged(changed);
            }
        }

        /// <summary>
        /// A unit type that wonders enable (<see cref="Effects.EnablesUnit"/>: Nuclear Msl. with the Manhattan Project) can be built only
        /// when one of these wonders has been built, isn't obsolete and the builder knows the advance of the wonder.
        /// The effect is permanent: it stays when the wonder is destroyed (<paramref name="destroyedWonders"/>).
        /// Unit types no wonder enables are not restricted.
        /// </summary>
        public static bool IsUnitEnabled(IEnumerable<Civilization> civilizations, ISet<int> destroyedWonders,
            IEnumerable<Improvement> wonders, Civilization builder, int unitType)
        {
            var civs = civilizations as IList<Civilization> ?? civilizations.ToList();
            var gates = wonders.Where(w => w.Effects.TryGetValue(Effects.EnablesUnit, out var enabled) && enabled == unitType).ToList();
            if (gates.Count == 0) return true;
            return gates.Any(w => !IsObsolete(civs, w) &&
                                  (destroyedWonders.Contains(w.Type) || civs.Any(civ => civ.Cities.Any(city => city.ImprovementExists(w.Type)))) &&
                                  (w.Prerequisite < 0 || (builder.Advances != null && w.Prerequisite < builder.Advances.Length &&
                                                         builder.Advances[w.Prerequisite])));
        }

        /// <summary>
        /// A wonder becomes obsolete for everybody as soon as any civilization knows the advance that ends it.
        /// </summary>
        public static bool IsObsolete(IEnumerable<Civilization> civilizations, Improvement wonder) =>
            wonder.ExpiresAt >= 0 && civilizations.Any(civ =>
                civ.Advances != null && wonder.ExpiresAt < civ.Advances.Length && civ.Advances[wonder.ExpiresAt]);

        /// <summary>
        /// Refreshes <see cref="Improvement.IsObsolete"/> on every wonder. Call after any advance is learned or lost and after loading.
        /// </summary>
        public static void UpdateObsolescence(this IGame game)
        {
            foreach (var improvement in game.Rules.Improvements)
            {
                if (!improvement.IsWonder) continue;
                improvement.IsObsolete = IsObsolete(game.AllCivilizations, improvement);
                foreach (var provided in improvement.ProvidedImprovements)
                {
                    provided.Resolved ??= provided.Improvement >= 0 && provided.Improvement < game.Rules.Improvements.Length
                        ? game.Rules.Improvements[provided.Improvement] : null;
                }
            }
        }

        /// <summary>
        /// The improvements of the city plus the ones active wonders of its owner provide (the Great Wall: City Walls),
        /// for code that needs their effects, e.g. in combat. Wonders reaching other civilizations' cities (Global scope)
        /// are not looked at here.
        /// </summary>
        public static List<Improvement> ImprovementsWithProvided(this City city)
        {
            var all = city.Improvements.ToList();
            foreach (var host in city.Owner.Cities)
            {
                foreach (var wonder in host.OrderedImprovements.Values)
                {
                    if (!wonder.IsWonder || wonder.IsObsolete) continue;
                    foreach (var provided in wonder.ProvidedImprovements)
                    {
                        if (provided.Resolved != null && provided.Scope.Reaches(host, city) &&
                            !all.Contains(provided.Resolved))
                        {
                            all.Add(provided.Resolved);
                        }
                    }
                }
            }

            return all;
        }

        /// <summary>
        /// The wonders that are built and haven't become obsolete, with the city that has each.
        /// </summary>
        public static List<(Improvement Wonder, City Host)> GetActiveWonders(this IGame game)
        {
            var active = new List<(Improvement, City)>();
            var obsolete = new Dictionary<int, bool>();
            foreach (var host in game.AllCities)
            {
                foreach (var improvement in host.OrderedImprovements.Values)
                {
                    if (!improvement.IsWonder) continue;
                    if (!obsolete.TryGetValue(improvement.Type, out var isObsolete))
                    {
                        obsolete[improvement.Type] = isObsolete = IsObsolete(game.AllCivilizations, improvement);
                    }

                    if (!isObsolete) active.Add((improvement, host));
                }
            }

            return active;
        }

        /// <summary>
        /// The improvements active wonders provide to the city (the Pyramids: a granary), as improvement indexes.
        /// </summary>
        public static HashSet<int> ProvidedImprovementTypes(IEnumerable<Civilization> civilizations, City city)
        {
            var civs = civilizations as IList<Civilization> ?? civilizations.ToList();
            var provided = new HashSet<int>();
            foreach (var host in civs.SelectMany(civ => civ.Cities))
            {
                foreach (var wonder in host.OrderedImprovements.Values)
                {
                    if (!wonder.IsWonder || wonder.ProvidedImprovements.Count == 0 || IsObsolete(civs, wonder)) continue;
                    foreach (var item in wonder.ProvidedImprovements.Where(p => p.Scope.Reaches(host, city)))
                    {
                        provided.Add(item.Improvement);
                    }
                }
            }

            return provided;
        }

        /// <summary>
        /// The improvements active wonders provide to the city that it doesn't have itself.
        /// </summary>
        public static List<Improvement> GetProvidedImprovements(this City city, IGame game) =>
            ProvidedImprovementTypes(game.AllCivilizations, city)
                .Where(type => type >= 0 && type < game.Rules.Improvements.Length && !city.ImprovementExists(type))
                .Select(type => game.Rules.Improvements[type])
                .ToList();

        /// <summary>
        /// Whether an effect of a wonder in the host city reaches the city.
        /// </summary>
        public static bool Reaches(this WonderEffectScope scope, City host, City city) => scope switch
        {
            WonderEffectScope.City => host == city,
            WonderEffectScope.Continent => host.Owner == city.Owner && host.Location.Map == city.Location.Map &&
                                     host.Location.Island == city.Location.Island,
            WonderEffectScope.Civilization => host.Owner == city.Owner,
            WonderEffectScope.Global => true,
            _ => false
        };

        public static bool IsWonderAvailable(this IGame game, Improvement wonder) =>
            IsWonderAvailable(game.AllCivilizations, game.DestroyedWonders, wonder);

        /// <summary>
        /// The city that has the wonder, or null when it isn't built (or was destroyed).
        /// </summary>
        public static City? FindWonderCity(this IGame game, Improvement wonder) =>
            game.AllCities.FirstOrDefault(city => city.ImprovementExists(wonder.Type));

        /// <summary>
        /// Leonardo's Workshop (the wonder effect <see cref="Effects.UnitUpgrade"/>): every unit of the civilization whose type
        /// is obsolete (it knows the advance that ends the type) is replaced by the type it upgrades to, provided it knows
        /// the advance that allows that type. A replacement that is obsolete itself is replaced in turn, so a unit goes
        /// straight to the newest type it can have. Upgraded units lose their veteran status and keep their share of
        /// hit points. One dialog is shown for each kind of upgrade.
        /// Run whenever the civilization learns an advance and when the wonder is built.
        /// TODO: also run when a city is acquired by bribery (there is no bribery in the engine yet).
        /// </summary>
        public static void UpgradeObsoleteUnits(this IGame game, Civilization civ)
        {
            var wonder = civ.Cities.SelectMany(c => c.OrderedImprovements.Values)
                .FirstOrDefault(i => i.IsWonder && !i.IsObsolete && i.Effects.ContainsKey(Effects.UnitUpgrade));
            if (wonder == null) return;

            var types = game.Rules.UnitTypes;
            var upgraded = new Dictionary<(int From, int To), List<Unit>>();
            var changedTiles = new HashSet<Tile>();
            foreach (var unit in civ.Units.ToList())
            {
                if (unit.Dead) continue;
                var oldType = unit.TypeDefinition;
                var target = ReplacementType(civ, types, oldType);
                if (target == oldType) continue;

                var oldHitpoints = unit.HitpointsBase;
                unit.TypeDefinition = target;
                unit.Veteran = false;
                if (oldHitpoints > 0)
                {
                    unit.HitPointsLost = Math.Clamp((int)Math.Round(unit.HitPointsLost * (double)unit.HitpointsBase / oldHitpoints),
                        0, Math.Max(0, unit.HitpointsBase - 1));
                }

                var key = (oldType.Type, target.Type);
                if (!upgraded.TryGetValue(key, out var list))
                {
                    upgraded[key] = list = [];
                }

                list.Add(unit);
                changedTiles.Add(unit.CurrentLocation);
            }

            if (upgraded.Count == 0) return;

            game.UpdateTiles(changedTiles.ToList());
            var player = game.Players[civ.Id];
            foreach (var ((fromType, _), units) in upgraded)
            {
                player?.UnitsUpgraded(units, types[fromType], wonder);
            }
        }

        /// <summary>
        /// The unit type that replaces an obsolete one (it knows the advance that ends the type) for the civilization:
        /// the end of the <see cref="UnitDefinition.UpgradeTo"/> chain while the civilization knows the advance that
        /// allows each type of it. The type itself when it isn't obsolete or has no replacement it can have.
        /// </summary>
        public static UnitDefinition ReplacementType(Civilization civ, UnitDefinition[] types, UnitDefinition type)
        {
            var target = type;
            for (var steps = 0; steps < types.Length; steps++)
            {
                if (!KnowsAdvance(civ, target.Until) || target.UpgradeTo < 0 || target.UpgradeTo >= types.Length) break;
                var next = types[target.UpgradeTo];
                if (next.Prereq == AdvancesConstants.No ||
                    next.Prereq != AdvancesConstants.Nil && !KnowsAdvance(civ, next.Prereq)) break;
                target = next;
            }

            return target;
        }

        private static bool KnowsAdvance(Civilization civ, int advance) =>
            advance >= 0 && civ.Advances != null && advance < civ.Advances.Length && civ.Advances[advance];
    }
}
