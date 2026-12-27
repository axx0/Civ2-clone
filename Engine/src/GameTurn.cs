using Civ2engine.Advances;
using Civ2engine.Production;
using System;
using System.Linq;
using Model.Constants;
using Model.Core.Cities;
using Model.Core.Player;
using Model.Core;
using System.Collections.Generic;

namespace Civ2engine
{
    public static class GameTurn
    {
        /// <summary>
        /// Updates the stats of all cities for the active player's turn.
        /// </summary>
        /// <param name="game">The game instance.</param>
        /// <param name="player">The active player.</param>
        /// <remarks>
        /// This method performs the following actions for each city:
        /// - Updates food storage and city size based on surplus/deficit
        /// - Handles civil disorder and "We Love the King Day" events
        /// - Manages production and item completion
        /// - Collects taxes and pays for city improvements
        /// - Contributes to research progress
        /// </remarks>
        public static void CitiesTurn(this Game game, IPlayer player)
        {
            foreach (var city in game.GetActiveCiv.Cities.ToList())
            {
                game.CityTurn(player, city);
            }
        }

        /// <summary>
        /// The highest population milestone (100,000 to 900,000 in steps of 100,000, then every million) that a
        /// population has reached (exactly the amount counts), or 0 if it hasn't reached the first one.
        /// </summary>
        public static int PopulationMilestoneFor(int population)
        {
            return population >= 1_000_000 ? population / 1_000_000 * 1_000_000 : population / 100_000 * 100_000;
        }

        /// <summary>
        /// Announces to the active civilization that its population passed a new milestone. Each milestone is
        /// announced once per game (the civilization keeps the highest one announced), and if several were
        /// passed at once only the highest is announced.
        /// </summary>
        public static void PopulationMilestoneTurn(this Game game, IPlayer player)
        {
            var civ = game.GetActiveCiv;
            var milestone = PopulationMilestoneFor(civ.Cities.Sum(city => city.GetPopulation()));

            if (civ.PopulationMilestone < 0)
            {
                // Not known yet (e.g. a classic save): what was passed before is not announced now
                civ.PopulationMilestone = milestone;
                return;
            }

            if (milestone > civ.PopulationMilestone)
            {
                civ.PopulationMilestone = milestone;
                player.PopulationMilestone(milestone);
            }
        }

        /// <summary>
        /// Once all cities of the active civilization were processed (so after its science for the turn): the owner of
        /// an active Great Library is given an advance that two other civilizations know.
        /// </summary>
        public static void GreatLibraryTurn(this Game game, IPlayer player)
        {
            var civ = game.GetActiveCiv;
            var library = civ.Cities.SelectMany(c => c.OrderedImprovements.Values)
                .FirstOrDefault(i => i.IsWonder && !i.IsObsolete && i.Effects.ContainsKey(Effects.GreatLibrary));
            if (library == null) return;

            var advance = AdvanceFunctions.FindGreatLibraryAdvance(game, civ);
            if (advance == null) return;

            var wasResearching = civ.ReseachingAdvance == advance.Index;
            game.GiveAdvance(advance.Index, civ);
            player.AdvanceFromGreatLibrary(library, advance.Index);

            // The advance being researched came as a gift: choose what to research next
            if (wasResearching)
            {
                var next = AdvanceFunctions.CalculateAvailableResearch(game, civ);
                if (next.Count > 0)
                {
                    player.SelectNewAdvance(next);
                }
            }
        }

        /// <summary>
        /// Processes one city for the start of its owner's turn (all cities one after the other is
        /// <see cref="CitiesTurn"/>). The game runs these as separate steps, so what a city shows the player
        /// (disorder, finished production...) can be dealt with before the next city is processed.
        /// </summary>
        public static void CityTurn(this Game game, IPlayer player, City city)
        {
            ProcessCityTurn(game, player, city);

            // With the Apollo Program every civilization sees the cities (their new size, disorder...)
            game.UpdateCityKnowledge([city.Location]);
        }

        private static void ProcessCityTurn(Game game, IPlayer player, City city)
        {
            var activeCiv = city.Owner;

            // The output was last worked out when the city was loaded or its citizens changed: bring it up to date, so
            // improvements and wonders built since (in this or in other cities) count
            city.CalculateOutput(activeCiv.Government, game);

            var currentScienceCost = AdvanceFunctions.CalculateScienceCost(game, activeCiv);

            var rules = game.Rules;

            var foodRows = rules.Cosmic.RowsFoodBox;
            var shieldRows = rules.Cosmic.RowsShieldBox;

            city.ImprovementSold = false;

            // Change food in storage
            city.FoodInStorage += city.SurplusHunger;

            var shields = city.Production;
            // Darwin's Voyage gives advances at once: this turn's research is over then
            var freeAdvancesGiven = false;

            //TODO: Combine these calls
            var tax = city.GetTax();
            var science = city.GetScience();

            // Change city size
            if (city.FoodInStorage < 0)
            {
                city.FoodInStorage = 0;
                city.ShrinkCity(game);

                game.UpdateTiles([city.Location]);
                player.CityDecrease(city);
            }
            else if (city.SurplusHunger < 0 && city.FoodInStorage + city.SurplusHunger < 0)
            {
                player.FoodShortage(city);
            }
            else
            {
                var maxFood = (city.Size + 1) * foodRows;
                if (city.FoodInStorage > maxFood)
                {
                    var needed = city.GetImprovementNeededToGrow(game);
                    if (needed == null)
                    {
                        city.GrowCity(game);
                        city.ResetFoodStorage(foodRows, game);
                    }
                    else
                    {
                        // The food box is emptied as if the city had grown (a Granary keeps its share) but the size stays
                        city.ResetFoodStorage(foodRows, game);
                        player.CityGrowthHalted(city, needed);
                    }
                }
            }

            // The mood of the city is worked out when it is the city's turn to be processed
            var moods = city.GetMoods(game);
            city.HappyCitizens = moods.Happy;
            city.UnhappyCitizens = moods.Unhappy + moods.Angry;
            city.AngryCitizens = moods.Angry;

            if (city.UnhappyCitizens > 0)
            {
                if (city.WeLoveKingDay)
                {
                    player.WeLoveTheKingCanceled(city);
                    city.WeLoveKingDay = false;
                }

                if (moods.IsDisorder)
                {
                    player.CivilDisorder(city);
                    city.CivilDisorder = true;
                    return;
                }

                if (city.CivilDisorder)
                {
                    city.CivilDisorder = false;
                    player.OrderRestored(city);
                }

            }
            else
            {
                if (city.CivilDisorder)
                {
                    city.CivilDisorder = false;
                    player.OrderRestored(city);
                }

                if (moods.IsCelebrating)
                {
                    if (!city.WeLoveKingDay)
                    {
                        player.WeLoveTheKingStarted(city);
                    }

                    city.WeLoveKingDay = true;
                }
            }

            // A unit type that became obsolete is replaced in production by the type that succeeds it (the shields stay)
            if (city.ItemInProduction is UnitProductionOrder { UnitDefinition: var obsoleteType })
            {
                var replacement = WonderFunctions.ReplacementType(activeCiv, rules.UnitTypes, obsoleteType);
                if (replacement != obsoleteType)
                {
                    var replacementOrder = ProductionPossibilities.GetAllowedProductionOrders(city)
                        .OfType<UnitProductionOrder>().FirstOrDefault(o => o.UnitDefinition == replacement);
                    if (replacementOrder != null)
                    {
                        city.ItemInProduction = replacementOrder;
                        player.CityProductionUpgraded(city, obsoleteType, replacement);
                    }
                }
            }

            if (!ProductionPossibilities.ProductionValid(city))
            {
                // A building or wonder the city has just built stays in production (the player is told every turn until it is
                // changed): its shields keep adding up and nothing is built when they reach the cost.
                var alreadyBuilt = city.ItemInProduction is BuildingProductionOrder built &&
                                   city.ImprovementExists(built.Improvement.Type);
                var newItem = alreadyBuilt ? null : ProductionPossibilities.AutoNext(city);

                player.CantProduce(city, newItem);

                if (newItem != null)
                {
                    city.ItemInProduction = newItem;
                }
            }

            // With Capitalization nothing is built and the stored shields stay as they are
            var capitalizing = city.IsCapitalizing();
            if (!capitalizing)
            {
                city.ShieldsProgress += shields;
            }

            if (capitalizing)
            {
                // Nothing to complete
            }
            else if (city.ShieldsProgress >= city.ItemInProduction.Cost * shieldRows)
            {
                if (city.ItemInProduction.CompleteProduction(city, rules))
                {
                    city.ShieldsProgress = 0;

                    // What the new improvement changes counts at once, for a wonder also in the other cities
                    List<City> affected = city.ItemInProduction is BuildingProductionOrder { Improvement.IsWonder: true }
                        ? game.AllCities.ToList()
                        : [city];
                    foreach (var affectedCity in affected)
                    {
                        affectedCity.CalculateOutput(affectedCity.Owner.Government, game);
                    }

                    player.CityProductionComplete(city);

                    if (city.ItemInProduction is BuildingProductionOrder { Improvement.IsWonder: true } wonderOrder)
                    {
                        freeAdvancesGiven = game.WonderCompleted(player, city, wonderOrder.Improvement);
                    }
                }
            }
            else if (city.ItemInProduction is BuildingProductionOrder { Improvement.IsWonder: true } almostOrder &&
                     city.ShieldsProgress + shields >= city.ItemInProduction.Cost * shieldRows)
            {
                // The wonder is completed at the next turn change: the other civilizations are told it is nearly done
                foreach (var other in game.Players.Where(p => p != null && p != player))
                {
                    other.ForeignWonderAlmostBuilt(city, almostOrder.Improvement);
                }
            }

            // Capitalization: the shields of the city are paid out as gold
            activeCiv.Money += tax + city.GetCapitalizationGold();

            foreach (var cityImprovement in city.Improvements)
            {
                var upkeep = activeCiv.UpkeepOf(cityImprovement);
                if (upkeep > 0)
                {
                    if (activeCiv.Money >= upkeep)
                    {
                        activeCiv.Money -= upkeep;
                    }
                    else
                    {
                        //Sell it !!
                        city.SellImprovement(cityImprovement);
                        activeCiv.Money += cityImprovement.Cost;
                        player.CantMaintain(city, cityImprovement);
                    }
                }
            }

            if (science > 0 && !freeAdvancesGiven)
            {
                activeCiv.Science += science;
                if (activeCiv.ReseachingAdvance < 0)
                {
                    var researchPossibilities = AdvanceFunctions.CalculateAvailableResearch(game, activeCiv);
                    player.SelectNewAdvance(researchPossibilities);
                }
                else if (currentScienceCost <= activeCiv.Science)
                {
                    // Giving the advance first lets wonders it makes obsolete announce that before the new advance is
                    var researched = activeCiv.ReseachingAdvance;
                    game.GiveAdvance(researched, activeCiv);
                    player.NotifyAdvanceResearched(researched);

                    // Ask what to research next straight away, after the "advance researched" notice
                    var nextResearch = AdvanceFunctions.CalculateAvailableResearch(game, activeCiv);
                    if (nextResearch.Count > 0)
                    {
                        player.SelectNewAdvance(nextResearch);
                    }
                    activeCiv.Science -= currentScienceCost;
                }
            }
        }

        /// <summary>
        /// What a wonder that was just built does besides being in the city: the other civilizations are told, Leonardo's Workshop
        /// upgrades the obsolete units, the Apollo Program shows the whole map to every civilization and Darwin's Voyage gives
        /// advances. Used for wonders built by the city's production and by the cheat button.
        /// </summary>
        /// <returns>True when the owner was given advances (the research of this turn is used up)</returns>
        public static bool WonderCompleted(this Game game, IPlayer player, City city, Improvement wonder)
        {
            foreach (var other in game.Players.Where(p => p != null && p != player))
            {
                other.ForeignWonderBuilt(city, wonder);
            }

            game.UpgradeObsoleteUnits(city.Owner);

            if (wonder.Effects.ContainsKey(Effects.RevealsMap))
            {
                game.RevealMapToAll(wonder);
            }

            var freeAdvances = wonder.Effects.GetValueOrDefault(Effects.FreeAdvances);
            if (freeAdvances > 0)
            {
                game.GiveFreeAdvances(player, city.Owner, freeAdvances);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Darwin's Voyage: the advance being researched is discovered at once and the rest of the advances are chosen by the
        /// player, one by one (the AI chooses for itself). The research progress is set to 0 and the player is asked what to
        /// research next at the end.
        /// </summary>
        public static void GiveFreeAdvances(this Game game, IPlayer player, Civilization civ, int count)
        {
            if (count > 0 && civ.ReseachingAdvance >= 0)
            {
                var researched = civ.ReseachingAdvance;
                game.GiveAdvance(researched, civ);
                player.NotifyAdvanceResearched(researched);
                count--;
            }

            civ.Science = 0;
            ChooseFreeAdvance(game, player, civ, count);
        }

        private static void ChooseFreeAdvance(Game game, IPlayer player, Civilization civ, int remaining)
        {
            var possibilities = AdvanceFunctions.CalculateAvailableResearch(game, civ);
            if (remaining <= 0 || possibilities.Count == 0)
            {
                // Back to normal research
                if (civ.ReseachingAdvance < 0 && possibilities.Count > 0)
                {
                    player.SelectNewAdvance(possibilities);
                }

                return;
            }

            player.SelectFreeAdvance(possibilities, advance =>
            {
                game.GiveAdvance(advance.Index, civ);
                player.NotifyAdvanceResearched(advance.Index);
                ChooseFreeAdvance(game, player, civ, remaining - 1);
            });
        }
    }
}