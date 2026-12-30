using System;
using System.Collections.Generic;
using System.Linq;
using Civ2engine.Advances;
using Civ2engine.Enums;
using Civ2engine.Events;
using Civ2engine.MapObjects;
using Civ2engine.Production;
using Civ2engine.Scripting;
using Civ2engine.Scripting.ScriptObjects;
using Civ2engine.Scripting.UnitActions;
using Civ2engine.UnitActions;
using Civ2engine.Units;
using Model.Core;
using Model.Core.Advances;
using Model.Core.Cities;
using Model.Core.GoodyHuts.Outcomes;
using Model.Core.Mapping;
using Model.Core.Player;
using Model.Core.Production;
using Model.Core.Units;
using Neo.IronLua;

namespace Civ2engine
{
    public class AiPlayer(int difficultyLevel, Civilization civilization, Tile tile0, Game game, AiInterface ai)
        : IPlayer
    {
        public AiInterface Ai { get; } = ai;
        public Civilization Civilization { get; } = civilization;

        public int DifficultyLevel { get; } = difficultyLevel;

        public void WeLoveTheKingCanceled(City city)
        {
        }

        public Tile ActiveTile { get; set; } = civilization.Units.FirstOrDefault()?.CurrentLocation ??
                                               civilization.Cities.FirstOrDefault()?.Location ?? tile0;

        public Unit? ActiveUnit { get; private set; }

        public List<Unit> WaitingList { get; } = [];

        public void CivilDisorder(City city)
        {
        }

        public void OrderRestored(City city)
        {
        }

        public void WeLoveTheKingStarted(City city)
        {
        }

        public void CantMaintain(City city, Improvement cityImprovement)
        {
        }

        public void SelectNewAdvance(List<Advance> researchPossibilities)
        {
            var res = Ai.Call(AiEvent.ResearchComplete,
                new LuaTable
                {
                    {
                        "researchPossibilities",
                        LuaTable.pack(researchPossibilities.Select(object (a) => new Tech(game.Rules.Advances, a.Index))
                            .ToArray())
                    }
                });
            if (res is not null && res.Count > 0)
            {
                Civilization.ReseachingAdvance = res.Values[0] switch
                {
                    Tech tech => tech.id,
                    Advance advance => advance.Index,
                    int index and >= 0 when index < researchPossibilities.Count => researchPossibilities[index].Index,
                    _ => game.Random.ChooseFrom(researchPossibilities).Index
                };
            }
        }

        public void CantProduce(City city, IProductionOrder? newItem)
        {
            
        }

        public void CityProductionComplete(City city)
        {
            var productionOrders = ProductionPossibilities.GetAllowedProductionOrders(city);
            Ai.Call(AiEvent.CityProductionComplete, new LuaTable { { "city", city }, { "productionOrders", productionOrders } });
        }

        public void AdvanceFromGreatLibrary(Improvement library, int advance)
        {
        }

        public void PopulationMilestone(int milestone)
        {
        }

        public void ForeignWonderBuilt(City city, Improvement wonder)
        {
        }

        public void ForeignWonderAlmostBuilt(City city, Improvement wonder)
        {
        }

        public void MapRevealedByWonder(Improvement wonder)
        {
        }

        public void WonderObsolete(Improvement wonder, int advance)
        {
        }

        public IInterfaceCommands Ui { get; } = null;
        public string AIScript { get; set; } = civilization.PlayerType == PlayerType.Barbarians ? "barbarian.ai" : "default.ai";

        public void NotifyImprovementEnabled(TerrainImprovement improvement, int level)
        {
            // 
        }

        public void MapChanged(List<Tile> tiles)
        {
            //Does the AI care?
        }

        public void WaitingAtEndOfTurn()
        {
            //Call out to AI script to finalize turn
            Ai.Call(AiEvent.TurnEnd, new LuaTable());

            //End turn (as a step of its own, after the ones already waiting)
            game.Scheduler.Schedule(game.ChoseNextCiv);
        }

        public void NotifyAdvanceResearched(int advance)
        {
            // What should the AI do??
        }

        public void FoodShortage(City city)
        {
            // What should the AI do??
        }

        public void CityGrowthHalted(City city, Improvement improvement)
        {
            // What should the AI do??
        }

        public void CityDecrease(City city)
        {
            // What should the AI do??
        }

        public void TurnStart(int turnNumber)
        {
            WaitingList.Clear();
            Ai.Call(AiEvent.TurnStart, new LuaTable { { "Turn", turnNumber } });
        }

        /// <summary>
        /// Counts unit activations; a unit's scheduled actions stop once another unit has been activated
        /// </summary>
        private int _activation;

        public void SetUnitActive(Unit? unit, bool move)
        {
            _activation++;
            ActiveUnit = unit;
            if (unit == null) return;

            if (unit.CurrentLocation != null) ActiveTile = unit.CurrentLocation;
            if (!move) return;

            // One action per scheduler step, so a user interface can show each move before the next one
            var activation = _activation;
            game.Scheduler.Schedule(() => RunNextAction(unit, null, activation));
        }

        /// <summary>
        /// Ask the AI script for the unit's next action and execute it, then schedule the following one.
        /// When the unit is done, the next unit is chosen.
        /// </summary>
        /// <param name="previous">Last action; repeated when the script gives no new one</param>
        /// <param name="activation">Activation this unit belongs to</param>
        private void RunNextAction(Unit unit, UnitAction? previous, int activation)
        {
            // Another unit was activated meanwhile (e.g. this one was told to wait)
            if (activation != _activation) return;

            if (unit.Dead || unit.MovePoints <= 0)
            {
                game.ChooseNextUnit();
                return;
            }

            var action = previous;
            var result = Ai.Call(AiEvent.UnitOrdersNeeded, new LuaTable { { "Unit", new UnitApi(unit, game) } });
            if (result is LuaResult { Count: > 0 } luaResult)
            {
                action = luaResult[0] switch
                {
                    UnitAction luaAction => luaAction,
                    TileApi tile => TileToAction(tile.BaseTile, unit),
                    "B" or "b" => new BuildCityAction(unit, game),
                    "F" or "f" => new FortifyAction(unit, game),
                    "W" or "w" => new WaitAction(unit, game, this),
                    _ => action
                };
            }

            action ??= new NothingAction(unit, game);
            var location = unit.CurrentLocation;
            var movePoints = unit.MovePoints;
            action.Execute();

            // Another unit was activated by the action (e.g. this one was told to wait)
            if (activation != _activation) return;

            // The action changed nothing (e.g. the game refused it): asking again would give the same answer
            // forever, so the unit's turn ends instead
            if (!unit.Dead && unit.CurrentLocation == location && unit.MovePoints == movePoints)
            {
                unit.MovePointsLost = unit.MaxMovePoints;
            }

            game.Scheduler.Schedule(() => RunNextAction(unit, action, activation));
        }

        private void CallUnitsLost(LuaTable units, Unit? by)
        {
            var args = new LuaTable { { "Units", units } };
            if (by != null)
            {
                args.Add("By", new UnitApi(by, game));
            }

            Ai.Call(AiEvent.UnitsLost, args);
        }

        public void UnitLostAtSea(Unit unit)
        {
        }

        public void UnitsUpgraded(IReadOnlyList<Unit> units, UnitDefinition from, Improvement wonder)
        {
        }

        public void CityProductionUpgraded(City city, UnitDefinition from, UnitDefinition to)
        {
        }

        public void SelectFreeAdvance(List<Advance> possibilities, Action<Advance> chosen)
        {
            chosen(ai.Random.ChooseFrom(possibilities));
        }

        public void SelectGovernment(List<int> governments, Action<int> chosen)
        {
            chosen(game.BestGovernment(governments));
        }

        public void GovernmentChanged()
        {
        }

        public void UnitPromoted(Unit unit)
        {
        }

        public void UnitLost(Unit unit, Unit? killedBy)
        {
            var units = new LuaTable { new UnitApi(unit, game) };
            CallUnitsLost(units, killedBy);
        }

        public void UnitsDestroyed(List<Unit> deadUnits, Unit killer)
        {
        }

        public void UnitsLost(List<Unit> deadUnits, Unit? killedBy)
        {
            var units = new LuaTable();
            foreach (var u in deadUnits)
            {
                units.Add(new UnitApi(u, game));
            }
            CallUnitsLost(units, killedBy);
        }

        public void UnitMoved(Unit unit, Tile tileTo, Tile tileFrom)
        {
            Ai.Call(AiEvent.UnitMoved, new LuaTable { { "Unit", new UnitApi(unit, game) }, { "TileTo", new TileApi(tileTo, game)}, { "TileFrom", new TileApi(tileFrom, game)} });
        }

        public void CombatHappened(CombatEventArgs combatEventArgs)
        {
            //TODO: Does the AI care?
        }

        public void MoveBlocked(Unit unit, BlockedReason blockedReason)
        {
            //TODO: Does the AI care? Can this even happen?
        }

        public void GoodyHutTriggered(Unit unit, GoodyHutOutcomeResult outcome)
        {
        }

        /// <summary>
        /// Determines and assigns a technology from the provided list of advances, based on AI logic or random selection.
        ///
        ///  Note: if the AI has no specific logic, it will randomly select a technology from the provided list.
        ///         if the AI logic returns a number it will first be treated as an index into the provided list of advances, and then a general advance index
        ///          if it returns an Advance or Tech it will be given even if not in the provided techs list
        /// 
        /// </summary>
        /// <param name="techs">A list of potential technological advances gained from conquest.</param>
        public void SelectTechFromConquest(List<Advance> techs)
        {
            int result;
            var luaResult = Ai.Call(AiEvent.SelectTechFromConquest, new LuaTable { { "Techs", techs.Select(t => new Tech(game.Rules.Advances, t.Index)).ToList() } });
            if(luaResult is { Count: > 0})
            {
                result = luaResult[0] switch
                {
                    int index and >= 0 when index < techs.Count => techs[index].Index,
                    int index when index > techs.Count => index % game.Rules.Advances.Length,
                    Advance advance => advance.Index,
                    Tech tech => tech.id,
                    _ => ai.Random.ChooseFrom(techs).Index
                };
            }
            else
            {
                result = ai.Random.ChooseFrom(techs).Index;
            }
            game.GiveAdvance(result, Civilization);
        }

        public void CivDestroyed(Civilization destroyed, Civilization destroyer)
        {
        }

        public void CityLost(City city, int goldPlundered)
        {
            Ai.Call(AiEvent.CityLost, new LuaTable {{ "city", new CityApi(city, game)}});
        }

        public void CityCaptured(City city, int goldPlundered)
        {
            Ai.Call(AiEvent.CityCaptured, new LuaTable {{ "city", new CityApi(city, game)}});
        }

        private UnitAction? TileToAction(Tile tile, Unit unit)
        {
            if (tile == unit.CurrentLocation)
            {
                return new NothingAction(unit, game);
            }

            if (!unit.CurrentLocation.Neighbours().Contains(tile))
            {
                return new GotoAction(unit, tile, game);
            }
            
            if (tile.UnitsHere.Count > 0 && tile.UnitsHere[0].Owner.Id != unit.Owner.Id)
            {
                return MovementFunctions.CanAttack(unit, tile, out _)
                    ? new AttackAction(unit, tile, game)
                    : new NothingAction(unit, game);
            }
            return new MoveAction(unit, tile, game);
        }
    }
}