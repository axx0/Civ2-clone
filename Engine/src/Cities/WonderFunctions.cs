using System.Collections.Generic;
using System.Linq;
using Model.Core;
using Model.Core.Cities;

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
    }
}
