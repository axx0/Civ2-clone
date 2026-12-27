using System;
using System.Collections.Generic;
using System.Linq;
using Civ2engine.Enums;
using Civ2engine.MapObjects;
using Civ2engine.Production;
using Civ2engine.Terrains;
using Model.Constants;
using Model.Core;
using Model.Core.Advances;

namespace Civ2engine.Advances
{
    public static class AdvanceFunctions
    {
        private static AdvanceResearch[] _researched;

        private static int _mapSizeAdjustment;
        
        public static void SetupTech(this Game game)
        {
            _researched = game.Rules.Advances.OrderBy(a=>a.Index).Select(a=> new AdvanceResearch()).ToArray();
            
            _mapSizeAdjustment = game.TotalMapArea / 1000;

            foreach (var civilization in game.AllCivilizations)
            {
                SetEpoch(game, civilization);

                for (var advanceIndex = 0; advanceIndex < game.Rules.Advances.Length; advanceIndex++)
                {
                    if (civilization.Advances.Length <= advanceIndex || !civilization.Advances[advanceIndex]) continue;

                    foreach (var effect in game.Rules.Advances[advanceIndex].Effects
                                 .Where(effect => effect.Key != Effects.EpochTech))
                    {
                        civilization.GlobalEffects[effect.Key] = civilization.GlobalEffects.GetValueOrDefault(effect.Key) + effect.Value;
                    }
                }
            }
            
            ProductionPossibilities.InitializeProductionLists(game.AllCivilizations, ProductionOrder.GetAll( game.Rules), game.DestroyedWonders);
            game.UpdateObsolescence();
        }
        
        public static bool HasAdvanceBeenDiscovered(this Game game, int advanceIndex, int byCiv = -1)
        {
            return HasAdvanceBeenDiscovered(advanceIndex) &&
                   (byCiv == -1 || game.AllCivilizations[byCiv].Advances[advanceIndex]);
        }
        
        public static bool HasAdvanceBeenDiscovered(int advanceIndex)
        {
            var research = _researched[advanceIndex];
            return research.Discovered;
        }

        public static void RemoveAdvance(this Game game, int advanceIndex, Civilization civilization)
        {
            if (!civilization.Advances[advanceIndex]) return;

            foreach (var effect in game.Rules.Advances[advanceIndex].Effects)
            {
                if (effect.Key == Effects.EpochTech)
                {
                    SetEpoch(game, civilization);
                }
                else
                {
                    civilization.GlobalEffects[effect.Key] = civilization.GlobalEffects.GetValueOrDefault(effect.Key) - effect.Value;
                }
            }

            civilization.Advances[advanceIndex] = false;
            var allOrders = ProductionOrder.GetAll(game.Rules);
            ProductionPossibilities.RemoveItems(civilization.Id,
                allOrders.Where(i => i.RequiredTech == advanceIndex));
            ProductionPossibilities.AddItems(civilization.Id,
                allOrders.Where(o => o.ExpiresTech == advanceIndex && o.CanBuild(civilization)));
            game.UpdateObsolescence();
        }

        private static void SetEpoch(Game game, Civilization civilization)
        {
            civilization.Epoch = game.Rules.Advances.Where(a => a.Effects.ContainsKey(Effects.EpochTech))
                .GroupBy(a => a.Effects[Effects.EpochTech])
                .Where(techs => techs.All(t => t.Index < civilization.Advances.Length && civilization.Advances[t.Index])).Select(t => t.Key)
                .DefaultIfEmpty(0).Max();
        }

        public static void GiveAdvance(this IGame game, int advanceIndex, Civilization civilization)
        {
            var research = _researched[advanceIndex];
            if(civilization.Advances[advanceIndex]) return;
            if(civilization.AllowedAdvanceGroups[game.Rules.Advances[advanceIndex].AdvanceGroup] == AdvanceGroupAccess.Prohibited) return;

            ApplyCivAdvance(game, advanceIndex, civilization, research, civilization.Id);
        }

        private static void ApplyCivAdvance(IGame game, int advanceIndex, Civilization civilization, AdvanceResearch research,
            int targetCiv)
        {
            if (!research.Discovered)
            {
                research.DiscoveredBy = targetCiv;
                game.History.AdvanceDiscovered(advanceIndex, civilization);
            }

            if (civilization.ReseachingAdvance == advanceIndex)
            {
                civilization.ReseachingAdvance = AdvancesConstants.No;
            }

            foreach (var effect in game.Rules.Advances[advanceIndex].Effects)
            {
                if (effect.Key == Effects.EpochTech)
                {
                    if (civilization.Epoch < effect.Value)
                    {
                        var hasAllEpochTechs = game.Rules.Advances.Where(a =>
                            a.Effects.ContainsKey(Effects.EpochTech) && a.Effects[Effects.EpochTech] == effect.Value).All(a=>a.Index == advanceIndex || civilization.Advances[a.Index]);
                        if (hasAllEpochTechs)
                        {
                            civilization.Epoch = effect.Value;
                        }
                    } 
                }
                else
                {
                    civilization.GlobalEffects[effect.Key] = civilization.GlobalEffects.GetValueOrDefault(effect.Key) + effect.Value;
                }
            }

            foreach (var improvement in game.TerrainImprovements.Values)
            {
                for (var level = 0; level < improvement.Levels.Count; level++)
                {
                    if (improvement.Levels[level].RequiredTech != advanceIndex) continue;
                    
                    game.Players[civilization.Id].NotifyImprovementEnabled(improvement, level);

                    if (!improvement.AllCitys) continue;
                    var locations = civilization.Cities
                        .Select(c => c.Location)
                        .Select(tile => new
                        {
                            tile,
                            terrain = improvement.AllowedTerrains[tile.Z]
                                .FirstOrDefault(t => t.TerrainType == (int)tile.Type)
                        })
                        .Where(t => t.terrain is not null)
                        .Select(loc =>
                        {
                            loc.tile.AddImprovement(improvement, loc.terrain, level,
                                game.Rules.Terrains[loc.tile.Z], loc.tile.GetCivsVisibleTo(game));
                            return loc.tile;
                        }).ToList();
                    game.UpdateTiles(improvement.HasMultiTile ? locations.Concat(locations.SelectMany(l=> l.Neighbours())).ToList() : locations );
                }
            }

            if (civilization.Advances.Length < advanceIndex)
            {
                var advances = new bool[game.Rules.Advances.Length];
                Array.Copy(civilization.Advances, advances.Length, advances, 0, advances.Length);
                civilization.Advances = advances;
            }
            // Wonders that are built and still active when this advance is learned lose their effect with it
            var endingWonders = game.GetActiveWonders().Select(w => w.Wonder)
                .Where(w => w.ExpiresAt == advanceIndex).Distinct().ToList();
            civilization.Advances[advanceIndex] = true;

            var orders = ProductionOrder.GetAll(game.Rules);
            ProductionPossibilities.AddItems(targetCiv,
                orders.Where(i => i.RequiredTech == advanceIndex && i.CanBuild(civilization)));
            ProductionPossibilities.RemoveItems(targetCiv, orders.Where(o => o.ExpiresTech == advanceIndex));
            game.UpdateObsolescence();

            foreach (var wonder in endingWonders)
            {
                foreach (var player in game.Players.Where(p => p != null))
                {
                    player.WonderObsolete(wonder, advanceIndex);
                }
            }

            // A wonder that became obsolete stops working in the cities it reached
            if (endingWonders.Count > 0)
            {
                foreach (var city in game.AllCities)
                {
                    city.CalculateOutput(city.Owner.Government, game);
                }
            }

            // Leonardo's Workshop replaces the units that this advance made obsolete
            game.UpgradeObsoleteUnits(civilization);
        }

        public static int TotalAdvances(this IGame game, int targetCiv)
        {
            return game.AllCivilizations[targetCiv].Advances.Count(a => a);
        }

        /// <summary>
        ///  I'm not sure if this formula is correct I've just grabed if from https://forums.civfanatics.com/threads/tips-tricks-for-new-players.96725/
        /// </summary>
        /// <param name="game"></param>
        /// <param name="civ"></param>
        /// <returns></returns>
        public static int CalculateScienceCost(IGame game, Civilization civ)
        {
            if (civ.ReseachingAdvance < 0) return -1;
            var techParadigm = game.Rules.Cosmic.TechParadigm;
            var ourAdvances = TotalAdvances(game, civ.Id);
            var keyCivAdvances = TotalAdvances(game, civ.PowerRank);
            var techLead = (ourAdvances - keyCivAdvances) / 3;
            var baseCost = techParadigm + techLead;

            if (ourAdvances > 20)
            {
                baseCost += _mapSizeAdjustment;
            }

            return baseCost * (ourAdvances +1);

        }

        /// <summary>
        /// How many turns the research takes at the science of all the cities of the civilization (rounded up):
        /// the cost of an advance divided by the science per turn. -1 when no advance is being researched or there is no science.
        /// </summary>
        public static int TurnsPerDiscovery(IGame game, Civilization civ)
        {
            var cost = CalculateScienceCost(game, civ);
            if (cost <= 0) return -1;

            var science = civ.Cities.Sum(city => city.GetScience());
            return science <= 0 ? -1 : (cost + science - 1) / science;
        }

        /// <summary>
        /// The advance the Great Library gives its owner now: any advance the owner doesn't have yet (also one it
        /// couldn't research, prerequisites don't matter) that at least two other civilizations (not the barbarians) know.
        /// One advance per turn, chosen at random among those that qualify.
        /// TODO: in the original game the advance doesn't necessarily arrive the turn it becomes possible, it can take
        /// longer (how long is not known); here it is the same turn. Also unknown: whether the owner must have contact
        /// with the two civilizations (here they only need to be alive).
        /// </summary>
        public static Advance? FindGreatLibraryAdvance(IGame game, Civilization civ)
        {
            var others = game.AllCivilizations
                .Where(c => c != civ && c.Alive && c.PlayerType != PlayerType.Barbarians).ToList();
            var candidates = game.Rules.Advances.Where(a =>
                !a.Unavailable && !HasTech(civ, a.Index) && others.Count(c => HasTech(c, a.Index)) >= 2).ToList();
            return candidates.Count == 0 ? null : game.Random.ChooseFrom(candidates);
        }

        public static bool HasTech(Civilization civ, int tech)
        {
            if (tech < 0)
            {
                return tech == AdvancesConstants.Nil;
            }

            return tech < civ.Advances.Length && civ.Advances[tech];
        }

        public static List<Advance> CalculateAvailableResearch(Game game, Civilization activeCiv)
        {
            var allAvailable = game.Rules.Advances.Where(a =>
                !a.Unavailable &&
                activeCiv.AllowedAdvanceGroups[a.AdvanceGroup] == AdvanceGroupAccess.CanResearch &&
                HasTech(activeCiv, a.Prereq1) && HasTech(activeCiv, a.Prereq2) && (activeCiv.Advances.Length < a.Index || !activeCiv.Advances[a.Index])).ToList();
            
            //TODO: cull list based on difficulty
            return allAvailable.ToList();
        }
        
        /// <summary>
        /// Get a list of advances that can be taken by the active civilization from another civilization.
        ///
        ///     This could be used for diplomat/spy steals or gaining tech on city capture
        /// </summary>
        /// <param name="game">The game object</param>
        /// <param name="activeCiv">Civ gaining tech</param>
        /// <param name="fromCiv">Civ that has tech</param>
        /// <returns>List of takable techs</returns>
        public static List<Advance> CalculateResearchTheft(IGame game, Civilization activeCiv, Civilization fromCiv)
        {
            return game.Rules.Advances.Where(a =>
                !a.Unavailable &&
                activeCiv.AllowedAdvanceGroups[a.AdvanceGroup] == AdvanceGroupAccess.CanResearch &&
                HasTech(fromCiv, a.Index) && !HasTech(activeCiv, a.Index)).ToList();
        }
    }
}