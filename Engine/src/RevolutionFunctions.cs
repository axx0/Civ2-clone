using System;
using System.Collections.Generic;
using System.Linq;
using Civ2engine.Advances;
using Civ2engine.Enums;
using Model.Constants;
using Model.Core;
using Model.Core.Player;

namespace Civ2engine
{
    /// <summary>
    /// Changing the government: a revolution puts the civilization in Anarchy until the next "Oedo year" (every 4th turn, the
    /// numbers are in governments.lua), then it chooses a new government. Learning a government's advance in an Oedo year
    /// gives the choice at once, without Anarchy. The Statue of Liberty limits Anarchy to one turn and makes all governments available.
    /// (Anarchy (Civ2), Oedo year and Government (Civ2) on the wiki)
    /// </summary>
    public static class RevolutionFunctions
    {
        // Used when the governments.lua of a scenario doesn't have the rules of Anarchy
        private const int DefaultOedoCycle = 4;
        private const int DefaultMaxAnarchyTurns = 5;

        private static int AnarchyRule(IGame game, GovernmentEffects effect, int fallback) =>
            game.Rules.Governments.Length > (int)GovernmentType.Anarchy &&
            game.Rules.Governments[(int)GovernmentType.Anarchy].Effects.TryGetValue(effect, out var value)
                ? value
                : fallback;

        /// <summary>
        /// Whether the turn is an Oedo year (Anarchy ends, the government can be changed without it)
        /// </summary>
        public static bool IsOedoTurn(int turn, int cycle, int offset)
        {
            cycle = Math.Max(1, cycle);
            return ((turn - offset) % cycle + cycle) % cycle == 0;
        }

        /// <summary>
        /// The turn at which Anarchy that started in <paramref name="turn"/> ends: the first Oedo year after it, at most
        /// <paramref name="maxTurns"/> later, or the next turn with the Statue of Liberty.
        /// </summary>
        public static int EndOfAnarchy(int turn, int cycle, int offset, int maxTurns, bool shortAnarchy)
        {
            if (shortAnarchy) return turn + 1;

            cycle = Math.Max(1, cycle);
            var first = turn + 1;
            var next = first + ((offset - first) % cycle + cycle) % cycle;
            return Math.Min(next, turn + Math.Max(1, maxTurns));
        }

        public static bool IsOedoYear(this IGame game, int turn) =>
            IsOedoTurn(turn, AnarchyRule(game, GovernmentEffects.OedoCycle, DefaultOedoCycle),
                AnarchyRule(game, GovernmentEffects.OedoOffset, 0));

        public static int AnarchyEndTurn(this IGame game, Civilization civ, int startTurn) =>
            EndOfAnarchy(startTurn, AnarchyRule(game, GovernmentEffects.OedoCycle, DefaultOedoCycle),
                AnarchyRule(game, GovernmentEffects.OedoOffset, 0),
                AnarchyRule(game, GovernmentEffects.MaxAnarchyTurns, DefaultMaxAnarchyTurns),
                civ.WonderEffect(Effects.ShortAnarchy) > 0);

        public static bool InAnarchy(this Civilization civ) => civ.Government == (int)GovernmentType.Anarchy;

        /// <summary>
        /// A revolution can be started unless the civilization is in Anarchy already or the scenario forbids it
        /// </summary>
        public static bool CanStartRevolution(this IGame game, Civilization civ) =>
            !civ.InAnarchy() && civ.PlayerType != PlayerType.Barbarians && game.ScenarioData?.ForbidGovernmentSwitching != true;

        /// <summary>
        /// The governments (indexes of the rules) the civilization can choose after a revolution: Despotism, the ones whose
        /// advance it knows, or all of them with the Statue of Liberty. Never Anarchy.
        /// </summary>
        public static List<int> ChoosableGovernments(this IGame game, Civilization civ)
        {
            var all = civ.WonderEffect(Effects.AllGovernmentsAvailable) > 0;
            var governments = game.Rules.Governments;
            var choices = new List<int>();
            for (var i = 0; i < governments.Length; i++)
            {
                var effects = governments[i].Effects;
                if (effects.ContainsKey(GovernmentEffects.NotChoosable)) continue;
                if (!all && effects.TryGetValue(GovernmentEffects.RequiresAdvance, out var advance) &&
                    !AdvanceFunctions.HasTech(civ, advance))
                {
                    continue;
                }

                choices.Add(i);
            }

            return choices;
        }

        /// <summary>
        /// The government that the advance makes possible, -1 if it is not the advance of a government
        /// </summary>
        public static int GovernmentEnabledBy(this IGame game, int advance)
        {
            var governments = game.Rules.Governments;
            for (var i = 0; i < governments.Length; i++)
            {
                if (governments[i].Effects.TryGetValue(GovernmentEffects.RequiresAdvance, out var required) &&
                    required == advance)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Changes the government of the civilization at once: the title of the leader, the rates (within the new maximum) and the
        /// output of the cities. Changing to Anarchy starts a revolution that ends at <see cref="Civilization.RevolutionEndTurn"/>.
        /// </summary>
        public static void ChangeGovernment(this IGame game, Civilization civ, int government)
        {
            var rules = game.Rules.Governments[government];
            civ.Government = government;
            civ.LeaderTitle = civ.LeaderGender == 0 ? rules.TitleMale : rules.TitleFemale;
            civ.LimitRates(rules.MaxRatePercent);
            civ.RevolutionEndTurn = civ.InAnarchy() ? game.AnarchyEndTurn(civ, game.TurnNumber) : -1;
            civ.ApplyGovernment(game);
        }

        /// <summary>
        /// The revolution begins: Anarchy until the next Oedo year
        /// </summary>
        public static void StartRevolution(this IGame game, Civilization civ) =>
            game.ChangeGovernment(civ, (int)GovernmentType.Anarchy);

        /// <summary>
        /// Done at the start of the turn of the civilization (before its cities): when Anarchy is over the player chooses the government.
        /// </summary>
        public static void RevolutionTurn(this IGame game, IPlayer player)
        {
            var civ = player.Civilization;
            if (!civ.InAnarchy() || civ.PlayerType == PlayerType.Barbarians) return;

            // Anarchy that wasn't started by a revolution (a loaded game, a scenario): works out when it ends from now
            if (civ.RevolutionEndTurn < 0)
            {
                civ.RevolutionEndTurn = game.AnarchyEndTurn(civ, game.TurnNumber - 1);
            }

            if (game.TurnNumber >= civ.RevolutionEndTurn)
            {
                game.ChooseGovernment(player);
            }
        }

        /// <summary>
        /// The player chooses the new government (when the choice is made, possibly later after a dialog, the government changes
        /// and the player is told)
        /// </summary>
        public static void ChooseGovernment(this IGame game, IPlayer player)
        {
            var civ = player.Civilization;
            var choices = game.ChoosableGovernments(civ);
            if (choices.Count == 0) return;

            player.SelectGovernment(choices, government =>
            {
                game.ChangeGovernment(civ, government);
                player.GovernmentChanged();
            });
        }

        /// <summary>
        /// The government a computer player chooses: the one with the highest limit for the rates, then the latest in the rules.
        /// TODO: a real choice in the AI scripts
        /// </summary>
        public static int BestGovernment(this IGame game, IList<int> choices) =>
            choices.OrderByDescending(i => game.Rules.Governments[i].MaxRatePercent).ThenByDescending(i => i).First();
    }
}
