using Civ2engine.Enums;
using Civ2engine.Events;
using Civ2engine.MapObjects;
using Civ2engine.Terrains;
using Civ2engine.Units;
using Model.Core;
using Model.Core.Units;
using System;
using System.Collections.Generic;
using System.Linq;
using Civ2engine.Advances;
using Model.Constants;
using Model.Core.GameRules;
using Model.Core.Mapping;

namespace Civ2engine.UnitActions
{
    public static class MovementFunctions
    {
        public static void TryMoveNorth(IGame instance)
        {
            var activeUnit = instance.ActivePlayer.ActiveUnit;
            if (ActiveUnitCannotMove(activeUnit))
            {
                //TODO: Handle error
                return;
            }
            
            if (activeUnit!.Y - 2 >= 0)
            {
                MoveC2(instance, activeUnit, 0, -2);
            }
            else
            {
                instance.Players[activeUnit.Owner.Id].MoveBlocked(activeUnit, BlockedReason.EdgeOfMap);
                return;
            }

            CheckForUnitTurnEnded(instance, activeUnit);
        }

        public static void TryMoveNorthEast(IGame instance)
        {
            var activeUnit = instance.ActivePlayer.ActiveUnit;
            if (ActiveUnitCannotMove(activeUnit))
            {
                //TODO: Handle error
                return;
            }

            var map = activeUnit!.CurrentLocation!.Map;
            if (activeUnit.Y - 1 >= 0 && (!map.Flat || activeUnit.X + 1 < map.XDimMax))
            {
                if (!map.Flat && activeUnit.X == map.XDimMax - 1)
                {
                    MoveC2(instance, activeUnit, -map.XDimMax + 2, -1);
                }
                else
                {
                    MoveC2(instance, activeUnit, 1, -1);
                }
            }
            else
            {
                instance.Players[activeUnit.Owner.Id].MoveBlocked(activeUnit, BlockedReason.EdgeOfMap);
                return;
            }

            CheckForUnitTurnEnded(instance, activeUnit);
        }

        public static bool ActiveUnitCannotMove(Unit? activeUnit)
        {
            return activeUnit == null || activeUnit.Dead || activeUnit.CurrentLocation == null || activeUnit.TurnEnded;
        }

        private static void CheckForUnitTurnEnded(IGame game, Unit activeUnit)
        {
            if (activeUnit.MovePoints <= 0 || activeUnit.Dead)
            {
                game.ChooseNextUnit();
            }
        }

        public static void TryMoveEast(IGame instance)
        {
            var activeUnit = instance.ActivePlayer.ActiveUnit;
            if (ActiveUnitCannotMove(activeUnit))
            {
                //TODO: Handle error
                return;
            }

            var map = activeUnit!.CurrentLocation!.Map;
            if (activeUnit.X + 2 < map.XDimMax)
            {
                MoveC2(instance, activeUnit, 2, 0);
            }
            else if (!map.Flat)
            {
                MoveC2(instance, activeUnit, -map.XDimMax + 2, 0);
            }
            else
            {
                instance.Players[activeUnit.Owner.Id].MoveBlocked(activeUnit, BlockedReason.EdgeOfMap);
                return;
            }
            
            CheckForUnitTurnEnded(instance,activeUnit);
        }
        
        public static void TryMoveSouthEast(IGame instance)
        {
            var activeUnit = instance.ActivePlayer.ActiveUnit;
            if (ActiveUnitCannotMove(activeUnit))
            {
                //TODO: Handle error
                return;
            }

            var map = activeUnit!.CurrentLocation!.Map;
            if (activeUnit.Y + 1 < map.YDim && (!map.Flat || activeUnit.X + 1 < map.XDimMax))
            {
                if (!map.Flat && activeUnit.X == map.XDimMax - 1)
                {
                    MoveC2(instance, activeUnit, -map.XDimMax + 2, 1);
                }
                else
                {
                    MoveC2(instance, activeUnit, 1, 1);
                }
            }
            else
            {
                instance.Players[activeUnit.Owner.Id].MoveBlocked(activeUnit, BlockedReason.EdgeOfMap);
                return;
            }

            CheckForUnitTurnEnded(instance,activeUnit);
        }
        
        public static void TryMoveSouth(IGame instance)
        {
            var activeUnit = instance.ActivePlayer.ActiveUnit;
            if (ActiveUnitCannotMove(activeUnit))
            {
                //TODO: Handle error
                return;
            }

            var map = activeUnit!.CurrentLocation!.Map;
            if (activeUnit.Y + 2 < map.YDim)
            {
                MoveC2(instance, activeUnit, 0, 2);
            }
            else
            {
                instance.Players[activeUnit.Owner.Id].MoveBlocked(activeUnit, BlockedReason.EdgeOfMap);
                return;
            }

            CheckForUnitTurnEnded(instance,activeUnit);
        }

        public static void TryMoveSouthWest(IGame instance)
        {
            var activeUnit = instance.ActivePlayer.ActiveUnit;
            if (ActiveUnitCannotMove(activeUnit))
            {
                //TODO: Handle error
                return;
            }
            
            var map = activeUnit!.CurrentLocation!.Map;
            if (activeUnit.Y + 1 < map.YDim && (!map.Flat || activeUnit.X > 0))
            {
                if (!map.Flat && activeUnit.X == 0)
                {
                    MoveC2(instance, activeUnit, map.XDimMax - 2, 1);
                }
                else
                {
                    MoveC2(instance, activeUnit, -1, 1);
                }
            }
            else
            {
                instance.Players[activeUnit.Owner.Id].MoveBlocked(activeUnit, BlockedReason.EdgeOfMap);
                return;
            }

            CheckForUnitTurnEnded(instance, activeUnit);
        }

        public static void TryMoveWest(IGame instance)
        {
            var activeUnit = instance.ActivePlayer.ActiveUnit;
            if (ActiveUnitCannotMove(activeUnit))
            {
                //TODO: Handle error
                return;
            }

            var map = activeUnit!.CurrentLocation!.Map;
            if (activeUnit.X - 2 >= 0)
            {
                MoveC2(instance, activeUnit, -2, 0);
            }
            else if(!map.Flat)
            {
                MoveC2(instance, activeUnit, map.XDimMax-2, 0);
            }
            else
            {
                instance.Players[activeUnit.Owner.Id].MoveBlocked(activeUnit, BlockedReason.EdgeOfMap);
                return;
            }

            CheckForUnitTurnEnded(instance, activeUnit);
        }

        public static void TryMoveNorthWest(IGame instance)
        {
            var activeUnit = instance.ActivePlayer.ActiveUnit;
            if (ActiveUnitCannotMove(activeUnit))
            {
                //TODO: Handle error
                return;
            }

            var map = activeUnit!.CurrentLocation!.Map;
            if (activeUnit.Y - 1 >= 0 && (!map.Flat || (map.Flat && activeUnit.X > 0)))
            {
                if (!map.Flat && activeUnit.CurrentLocation.X == 0)
                {
                    MoveC2(instance, activeUnit, map.XDimMax - 1, -1);
                }
                else
                {
                    MoveC2(instance, activeUnit, -1, -1);
                }
            }
            else
            {
                instance.Players[activeUnit.Owner.Id].MoveBlocked(activeUnit, BlockedReason.EdgeOfMap);
                return;
            }

            CheckForUnitTurnEnded(instance, activeUnit);
        }

        public static void MoveC2(IGame game, Unit unit, int deltaX, int deltaY)
        {
            if (unit == null)
            {
                throw new NotSupportedException("No unit selected");
            }

            var destX = unit.X + deltaX;
            var destY = unit.Y + deltaY;

            var tileTo = unit.CurrentLocation.Map.TileC2(destX, destY);
            if (tileTo.UnitsHere.Count > 0 && tileTo.UnitsHere[0].Owner != unit.Owner)
            {
                if (!AttackAtTile(unit, game, tileTo)) return;
            }
            else
            {
                Moveto(game, unit, destX, destY);
            }

            if (unit.Domain == UnitGas.Air && unit.MovePoints == 0)
            {
                //TODO: Air unit out of fuel check
            }
        }

        internal static bool AttackAtTile(Unit unit, IGame game, Tile tileTo)
        {
            if (!CanAttack(unit, tileTo, out var blockedReason))
            {
                if (blockedReason != null)
                {
                    game.Players[unit.Owner.Id].MoveBlocked(unit, blockedReason.Value);
                }
#if DEBUG
                else if (tileTo.UnitsHere.Count == 0 && tileTo.CityHere == null)
                {
                    Console.WriteLine("No units on tile for attack");
                }
#endif
                return false;
            }

            Attack(game, unit, tileTo);
            return true;
        }

        /// <summary>
        /// Whether the unit is able to attack the tile (used for attacks and for the AI's choice of moves)
        /// </summary>
        /// <param name="blockedReason">Reason to tell the player, if the attack isn't possible and there is one</param>
        public static bool CanAttack(Unit unit, Tile tileTo, out BlockedReason? blockedReason)
        {
            blockedReason = null;

            if (unit.TypeDefinition.Type == (int)UnitType.NuclearMsl)
            {
                // TODO: Nuclear attack (its own animation, blast on the target and the 8 tiles around, population and pollution effects). Until it is done a nuclear missile can't attack.
                return false;
            }

            if (unit.AttackBase == 0)
            {
                blockedReason = BlockedReason.ZeroAttackStrength;
                return false;
            }

            if (tileTo.CityHere != null)
            {
                //Anything can attack or defend a city
                return true;
            }

            if (tileTo.Type == TerrainType.Ocean)
            {
                if (unit.Domain == UnitGas.Ground)
                {
                    // Ground units cannot attack into the sea
                    return false;
                }
            }
            else
            {
                if (unit.SubmarineAdvantagesDisadvantages)
                {
                    //Submarines can't attack land
                    return false;
                }
            }

            if (tileTo.UnitsHere.Count == 0)
            {
                return false;
            }

            if (!unit.CanAttackAirUnits && tileTo.UnitsHere.Any(u => u.Domain == UnitGas.Air))
            {
                blockedReason = BlockedReason.CannotAttackAirUnits;
                return false;
            }

            return true;
        }

        private static void Attack(IGame game, Unit attacker, Tile tile)
        {           

            // Primary defender is the unit with largest defense factor
            var defender = tile.UnitsHere[0];
            var groundDefenceFactor = tile.EffectsList.Where(e => e.Target == ImprovementConstants.GroundDefence).Sum(e=>e.Value);
            var defenseFactor = defender.DefenseFactor(attacker, tile, groundDefenceFactor);
            for (var i = 1; i < tile.UnitsHere.Count; i++)
            {
                var altDefenseFactor = tile.UnitsHere[i].DefenseFactor(attacker, tile, groundDefenceFactor);
                if (altDefenseFactor > defenseFactor)
                {
                    defender = tile.UnitsHere[i];
                    defenseFactor = altDefenseFactor;
                }
            }

            // Calculate odds of attacker winning combat (a round of battle)
            var attackFactor = attacker.AttackFactor(defender);
            if (attacker.MovePoints < game.Rules.Cosmic.MovementMultiplier)
            {
                //if attacker has less than one move point left attack at reduced strength
                attackFactor = attackFactor * attacker.MovePoints / game.Rules.Cosmic.MovementMultiplier;
            }

            //Calculate the firepower of the attacker and defender
            var fpA = attacker.FirepowerBase;
            var fpD = defender.FirepowerBase;

            if (attacker.Domain == UnitGas.Sea && defender.Domain == UnitGas.Ground)
            {
                // When a sea unit attacks a land unit, both units have their firepower reduced to 1
                fpA = 1;
                fpD = 1;
            }else if (attacker.Domain != UnitGas.Sea && defender.Domain == UnitGas.Sea &&
                      tile.Type != TerrainType.Ocean)
            {
                // Caught in port (A sea unit’s firepower is reduced to 1 when it is caught in port (or on a land square) by a land or air unit; The attacking air or land unit’s firepower is doubled)
                fpA *= 2;
                fpD = 1;
            }else if (attacker.Domain == UnitGas.Air && defender.Domain == UnitGas.Air && defender.FuelRange == 0)
            {
                // Helicopters attacked by fighters have firepower reduced to 1
                fpD = 1;
            }
            
            var probAttackerWins = defenseFactor >= attackFactor ? (attackFactor * 8 - 1) / (2 * defenseFactor * 8) : 1 - (defenseFactor * 8 + 1) / (2 * attackFactor * 8);

            // Battle -> Loop through combat rounds until a unit loses its HP
            var random = game.Random;
            var combatRoundsAttackerWins = new List<bool>();  // Register combat outcomes
            var attackerHitpoints = new List<int>();  // Register attacker hitpoints in each round
            var defenderHitpoints = new List<int>();  // Register defender hitpoints in each round
            do
            {
                var rand = random.Next(0, 1000) / 1000.0;
                var attackerWinsRound = probAttackerWins > rand;
                attackerHitpoints.Add(attacker.RemainingHitpoints);
                defenderHitpoints.Add(defender.RemainingHitpoints);
                if (attackerWinsRound)
                {
                    defender.HitPointsLost += fpA;
                    combatRoundsAttackerWins.Add(true);
                }
                else 
                { 
                    attacker.HitPointsLost += fpD;
                    combatRoundsAttackerWins.Add(false);
                }
            } while (attacker.RemainingHitpoints > 0 && defender.RemainingHitpoints > 0);

            var attackerWinsBattle = defender.RemainingHitpoints <= 0;
            attacker.ActedThisTurn = true;
            defender.ActedThisTurn = true;


            var combatEventArgs = new CombatEventArgs(UnitEventType.Attack, attacker, defender, combatRoundsAttackerWins, attackerHitpoints, defenderHitpoints);

            for (int civId = 0; civId < tile.Explored.Length; civId++)
            {
                if (tile.Explored[civId] && tile.Map.IsCurrentlyVisible(tile, civId))
                {
                    var player = game.Players[civId];
                    player.CombatHappened(combatEventArgs);
                }
            }
            
            if (attackerWinsBattle)
            {
                attacker.MovePointsLost += game.Rules.Cosmic.MovementMultiplier;
                // Defender loses - kill all units on the tile (except if on city & if in fortress/airbase)
                if (tile.CityHere != null ||
                    tile.EffectsList.Any(e => e.Target == ImprovementConstants.NoStackElimination))
                {
                    game.Players[defender.Owner.Id].UnitLost(defender, attacker);
                    defender.Dead = true;
                    if (tile.CityHere != null &&
                        !tile.CityHere.ImprovementsWithProvided().Any(i => i.Effects.ContainsKey(Effects.Walled)))
                    {
                        if (tile.CityHere.Size == 1)
                        {
                            // A size 1 city is destroyed, and every unit on the tile dies with it
                            var loser = tile.CityHere.Owner;
                            tile.CityHere.DestroyCity(game);
                            loser.CheckCivDestroyed(attacker.Owner, game);
                        }
                        else
                        {
                            tile.CityHere.ShrinkCity(game);
                        }
                        game.UpdateTiles([tile]);
                    }
                    //_casualties.Add(defender);
                    //_units.Remove(defender);
                }
                else
                {
                    var deadUnits = tile.UnitsHere.ToList();
                    tile.UnitsHere.Clear();
                    foreach (var unit in deadUnits)
                    {
                        unit.Dead = true;
                        //_casualties.Add(unit);
                        //_units.Remove(unit);
                    }
                    game.Players[defender.Owner.Id].UnitsLost(deadUnits, attacker);
                    game.Players[attacker.Owner.Id].UnitsDestroyed(deadUnits, attacker);
                }
            }
            else
            {
                
                attacker.Dead = true;
                game.Players[attacker.Owner.Id].UnitLost(attacker, defender);
                //_casualties.Add(attacker);
                //_units.Remove(attacker);
            }

            // The unit that survived the battle (attacker or defender) has a 50% chance of becoming a veteran
            var survivor = attackerWinsBattle ? attacker : defender;
            // A 50% chance to become a veteran, a certain one for units of a domain a wonder (Sun Tzu's) takes care of
            if (!survivor.Veteran && (survivor.Owner.WonderEffectForDomain(Effects.VeteranOnWin, (int)survivor.Domain) ||
                                      random.Next(2) == 0))
            {
                survivor.Veteran = true;
                game.Players[survivor.Owner.Id].UnitPromoted(survivor);
            }

        }

        private static void Moveto(IGame game, Unit unit, int destX, int destY)
        {
            var map = unit.CurrentLocation.Map;
            var tileFrom =  map.TileC2(unit.X, unit.Y);
            var tileTo = map.TileC2(destX, destY);
            if (!unit.IgnoreZonesOfControl && !IsFriendlyTile(tileTo, unit.Owner) && !IsEmptyEnemyCity(tileTo, unit.Owner) &&
                IsNextToEnemy(tileFrom, unit.Owner, unit.Domain) && IsNextToEnemy(tileTo, unit.Owner, unit.Domain))
            {
                game.Players[unit.Owner.Id].MoveBlocked(unit, BlockedReason.Zoc);
                return;
            }

            ExecuteUnitMove(game, unit, tileTo, tileFrom);
        }

        /// <summary>
        /// Explores the unit's tile and every tile inside its sight radius, and refreshes what its owner knows about them.
        /// </summary>
        public static void ExploreSightArea(Unit unit, IGame game)
        {
            var tiles = new List<Tile> { unit.CurrentLocation };
            tiles.AddRange(unit.CurrentLocation.Neighbours(unit.TwoSpaceVisibility));
            foreach (var tile in tiles)
            {
                tile.SetExplored(unit.Owner.Id);
            }
            game.UpdateTiles(tiles);
        }

        internal static void ExecuteUnitMove(IGame game, Unit unit, Tile tileTo, Tile tileFrom)
        {
            var isCity = tileTo.IsCityPresent;
            var unitMoved = isCity;
            var cosmicRules = game.Rules.Cosmic;
            var moveCost = cosmicRules.MovementMultiplier;
            switch (unit.Domain)
            {
                case UnitGas.Ground:
                {
                    if (tileTo.Type == TerrainType.Ocean)
                    {
                        //Check if we can board a ship there
                        var availableShip = tileTo.UnitsHere.FirstOrDefault(u =>
                            u.Owner == unit.Owner && u.ShipHold > u.CarriedUnits.Count);
                        if (availableShip != null)
                        {
                            availableShip.CarriedUnits.Add(unit);
                            moveCost = unit.MovePoints;
                            unit.InShip = availableShip;
                            unitMoved = true;
                            unit.Order = (int)OrderType.Sleep;
                        }

                        break;
                    }
                    
                    moveCost *= tileTo.MoveCost;
                    moveCost = MoveCost(tileTo, tileFrom, moveCost, cosmicRules);

                    // If alpine movement could be less use that
                    if (cosmicRules.AlpineMovement < moveCost && unit.Alpine)
                    {
                        moveCost = cosmicRules.AlpineMovement;
                    }

                    unitMoved = true;
                    break;
                }
                case UnitGas.Sea:
                {
                    if (tileTo.Type != TerrainType.Ocean)
                    {
                        if (!isCity && unit.CarriedUnits.Count > 0)
                        {
                            //Make landfall. We must capture the list since we want to modify it while we loop over it
                            var units = unit.CarriedUnits.ToList();
                            foreach (var u in units)
                            {
                                u.Order = (int)OrderType.NoOrders;
                                ExecuteUnitMove(game, u, tileTo, tileFrom);
                                u.InShip = null;
                            }

                            unit.CarriedUnits.Clear();
                            // It's okay to exit early here since the unit moved for the carried units will trigger the appropriate actions
                            return; 
                        }

                        break;
                    }

                    if (unit.ShipHold > 0 && unit.CarriedUnits.Count < unit.ShipHold)
                    {
                        if (tileFrom.Terrain.Type == TerrainType.Ocean)
                        {
                            foreach (var unaccountedUnit in tileFrom.UnitsHere
                                .Where(u => u.InShip == null &&
                                            u.Domain == UnitGas.Ground)
                                .Take(unit.ShipHold - unit.CarriedUnits.Count))
                            {
                                unaccountedUnit.InShip = unit;
                                unaccountedUnit.Order = (int)OrderType.Sleep;
                                unit.CarriedUnits.Add(unaccountedUnit);
                            }
                        }
                        else if (tileFrom.IsCityPresent)
                        {
                            foreach (var unaccountedUnit in tileFrom.UnitsHere
                                .Where(u => u.InShip == null &&
                                            u is { Domain: UnitGas.Ground, Order: (int)OrderType.Sleep })
                                .Take(unit.ShipHold - unit.CarriedUnits.Count))
                            {
                                unaccountedUnit.InShip = unit;
                                unit.CarriedUnits.Add(unaccountedUnit);
                            }
                        }
                    }

                    unitMoved = true;
                    break;
                }
                case UnitGas.Air:
                {
                    if (unit.InShip != null)
                    {
                        unit.InShip.CarriedUnits.Remove(unit);
                        unit.InShip = null;
                    }

                    if (tileTo.EffectsList.Any(e=>e.Target == ImprovementConstants.Airbase) || tileTo.IsCityPresent)
                    {
                        moveCost = unit.MovePoints;
                    }
                    else
                    {
                        var carrier = tileTo.UnitsHere.FirstOrDefault(u =>
                            u.CanCarryAirUnits && u.CarriedUnits.Count < 20);
                        if (carrier != null)
                        {
                            moveCost = unit.MovePoints;
                            carrier.CarriedUnits.Add(unit);
                            unit.InShip = carrier;
                        }
                    }

                    unitMoved = true;
                    break;
                }
                case UnitGas.Special:
                    unitMoved = true;
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }

            // If unit moved, update its X-Y coords
            if (unitMoved)
            {
                unit.MovePointsLost += moveCost;
                if (moveCost > 0)
                {
                    unit.ActedThisTurn = true;
                }
                // Set previous coords
                unit.PrevXy = [unit.X, unit.Y];

                // Set new coords
                unit.X = tileTo.X;
                unit.Y = tileTo.Y;
                unit.CurrentLocation = tileTo;
                if (unit.CarriedUnits.Count > 0)
                {
                    unit.CarriedUnits.ForEach(u =>
                    {
                        u.PrevXy = unit.PrevXy;
                        u.X = unit.X;
                        u.Y = unit.Y;
                        u.CurrentLocation = tileTo;
                    });
                    if (isCity) //If we're docking activate units carried
                    {
                        unit.CarriedUnits.ForEach(u =>
                        {
                            u.Order = (int)OrderType.NoOrders;
                            u.InShip = null;
                        });
                        unit.CarriedUnits.Clear();
                    }
                }
                else if (unit.InShip != null)
                {
                    unit.InShip.CarriedUnits.Remove(unit);
                    unit.InShip = null;
                }

                if (unit.Order != (int)OrderType.GoTo)
                {
                    unit.Order = (int)OrderType.NoOrders;
                }
                
                for (var civId = 0; civId < unit.CurrentLocation.Explored.Length; civId++)
                {
                    if (unit.CurrentLocation.Explored[civId])
                    {
                        game.Players[civId].UnitMoved(unit, tileTo, tileFrom);
                    }
                }
                
                game.ActivePlayer.ActiveTile = tileTo;
                var mapUpdates = new List<Tile>();
                foreach (var neighbourTile in tileTo.Neighbours(unit.TwoSpaceVisibility))
                {
                    mapUpdates.Add(neighbourTile);
                    if(!neighbourTile.IsExplored(unit.Owner.Id))
                    {
                        neighbourTile.SetExplored(unit.Owner.Id);
                    }
                }
                
                if(tileTo.CityHere != null && tileTo.CityHere.Owner.Id != unit.Owner.Id)
                {
                    // A unit that takes a city is back at full health
                    unit.HitPointsLost = 0;
                    var loser = tileTo.CityHere.Owner;
                    // Plunder = treasury * size of captured city / (sum of the loser's city sizes + 1),
                    // calculated before the city shrinks
                    var citySize = tileTo.CityHere.Size;
                    var totalCitySizes = loser.Cities.Sum(c => c.Size);
                    var plunder = (int)Math.Round((double)Math.Max(loser.Money, 0) * citySize / (totalCitySizes + 1));
                    if (citySize == 1)
                    {
                        // A size 1 city is destroyed when entered. The captor still gets the capture popup and the plunder.
                        var destroyed = tileTo.CityHere;
                        loser.Money -= plunder;
                        unit.Owner.Money += plunder;
                        game.Players[loser.Id].CityLost(destroyed, plunder);
                        game.Players[unit.Owner.Id].CityCaptured(destroyed, plunder);
                        destroyed.DestroyCity(game, unit);
                    }
                    else
                    {
                        tileTo.CityHere.ShrinkCity(game);
                    }
                    if (tileTo.CityHere != null)
                    {
                        tileTo.CityHere.EliminateCityUnits(game);
                        tileTo.CityHere.Owner = unit.Owner;
                        // The production progress doesn't carry over to the conqueror
                        tileTo.CityHere.ShieldsProgress = 0;
                        // Workers on tiles the conqueror hasn't explored are removed
                        foreach (var workedTile in tileTo.CityHere.WorkedTiles
                                     .Where(t => t != tileTo && !t.IsExplored(unit.Owner.Id)).ToList())
                        {
                            workedTile.WorkedBy = null;
                        }

                        loser.Money -= plunder;
                        unit.Owner.Money += plunder;
                        
                        game.Players[loser.Id].CityLost(tileTo.CityHere, plunder);

                        if (!game.ScenarioData.ForbidTechFromConquests)
                        {
                            var techs = AdvanceFunctions.CalculateResearchTheft(game, unit.Owner, loser);
                            if (techs.Count > 0)
                            {
                                game.Players[unit.Owner.Id].SelectTechFromConquest(techs);
                            }
                        }
                        game.Players[unit.Owner.Id].CityCaptured(tileTo.CityHere, plunder);
                        
                    }
                    tileTo.CancelGotoOrdersTo(game, unit.Owner);
                    loser.CheckCivDestroyed(unit.Owner, game);
                    mapUpdates.Add(tileTo);
                }else if (tileTo.HasGoodyHut)
                {
                    var outcome = tileTo.ConsumeGoodyHut(unit, game.Random);
                    game.Players[unit.Owner.Id].GoodyHutTriggered(unit, outcome);

                    mapUpdates.Add(tileTo);
                }

                if (mapUpdates.Count > 0)
                {
                    game.UpdateTiles(mapUpdates);
                }

                CheckTriremeLostAtSea(game, unit);
            }
        }

        /// <summary>
        /// A trireme whose turn ends (all its movement is used) at sea, not in a city and not next to land, may be lost
        /// with everything it carries: a 1 in <see cref="CosmicRules.ChanceTriremeLost"/> chance, for the human player only.
        /// </summary>
        public static void CheckTriremeLostAtSea(IGame game, Unit unit)
        {
            if (unit.Dead || !unit.ShipMustStayNearLand || unit.MovePoints > 0 ||
                unit.Owner.PlayerType != PlayerType.Local || unit.Owner.WonderEffect(Effects.SafeTriremes) > 0)
            {
                return;
            }

            var tile = unit.CurrentLocation;
            if (tile.CityHere != null || tile.Neighbours().Any(n => n.Type != TerrainType.Ocean))
            {
                return;
            }

            var chance = Math.Max(1, game.Rules.Cosmic.ChanceTriremeLost);
            if (game.Random.Next(chance) != 0)
            {
                return;
            }

            var lost = new List<Unit> { unit };
            lost.AddRange(unit.CarriedUnits);
            foreach (var deadUnit in lost)
            {
                deadUnit.Dead = true;
                tile.UnitsHere.Remove(deadUnit);
                deadUnit.InShip?.CarriedUnits.Remove(deadUnit);
            }
            unit.CarriedUnits.Clear();

            game.UpdateTiles([tile]);
            game.Players[unit.Owner.Id].UnitLostAtSea(unit);
        }

        internal static int MoveCost(Tile tileTo, Tile tileFrom, int moveCost, CosmicRules cosmicRules)
        {
            foreach (var movementEffect in tileFrom.EffectsList.Where(e =>
                         e.Target == ImprovementConstants.Movement)
                    )
            {
                var matchingEffect = tileTo.EffectsList.Where(e =>
                    e.Source == movementEffect.Source && e.Target == ImprovementConstants.Movement).MinBy(i=>i.Value);
                if (matchingEffect == null) continue;

                if (matchingEffect.Level < movementEffect.Level)
                {
                    if (matchingEffect.Value < moveCost)
                    {
                        moveCost = matchingEffect.Value;
                    }
                }
                else
                {
                    if (movementEffect.Value < moveCost)
                    {
                        moveCost = movementEffect.Value;
                    }
                }
            }

            if (cosmicRules.RiverMovement < moveCost && tileFrom.River && tileTo.River &&
                Math.Abs(tileTo.X - tileFrom.X) == 1 &&
                Math.Abs(tileTo.Y - tileFrom.Y) == 1) //For rivers only for diagonal movement
            {
                moveCost = cosmicRules.RiverMovement;
            }

            return moveCost;
        }

        internal static bool IsFriendlyTile(Tile tileTo, Civilization unitOwner)
        {
            return tileTo.UnitsHere.Any(u => u.Owner == unitOwner) ||
                   (tileTo.CityHere != null && tileTo.CityHere.Owner == unitOwner);
        }

        /// <summary>
        /// An enemy city with no units in it. Units can always move into it, ignoring zones of control.
        /// </summary>
        internal static bool IsEmptyEnemyCity(Tile tile, Civilization civ)
        {
            return tile.CityHere != null && tile.CityHere.Owner != civ && tile.UnitsHere.Count == 0;
        }

        internal static bool IsNextToEnemy(Tile tile, Civilization civ, UnitGas domain)
        {
            return tile.Neighbours().Any(t =>
                t.UnitsHere.Any(u => u.Owner != civ && u.InShip == null && u.Domain == domain));
        }

        public static IEnumerable<Tile> GetPossibleMoves(Tile tile, Unit unit)
        {
            var neighbours = unit switch
            {
                { Domain: UnitGas.Ground } => tile.Neighbours().Where(n =>
                    n.Type != TerrainType.Ocean || n.UnitsHere.Any(u =>
                        u.Owner == unit.Owner && u.ShipHold > 0 && u.CarriedUnits.Count < u.ShipHold)),

                { Domain: UnitGas.Sea, SubmarineAdvantagesDisadvantages: true } =>
                    tile.Neighbours().Where(t =>
                        t.Type == TerrainType.Ocean || (t.CityHere != null && t.CityHere.OwnerId == unit.Owner.Id)),
                { Domain: UnitGas.Sea } =>
                    tile.UnitsHere.Any(u =>
                        u is { Domain: UnitGas.Ground, MovePoints: > 0 } && u.InShip == unit)

                        ? tile.Neighbours().Where(n =>
                            !n.Terrain.Impassable)

                        : tile.Neighbours().Where(t => t.Type == TerrainType.Ocean ||
                                                       (t.CityHere != null && t.CityHere.OwnerId == unit.Owner.Id) ||
                                                       t.UnitsHere.Any(u => u.Owner != unit.Owner)),


                _ => tile.Neighbours().Where(n => !n.Terrain.Impassable)
            };
            if (unit.IgnoreZonesOfControl || !IsNextToEnemy(tile, unit.Owner, unit.Domain))
            {
                return neighbours;
            }
            return neighbours
                .Where(n => n.UnitsHere.Count > 0 || IsEmptyEnemyCity(n, unit.Owner) || !IsNextToEnemy(n, unit.Owner, unit.Domain));
        }

        public static IList<int> GetIslandsFor(Unit unit)
        {
            if (unit.Domain == UnitGas.Sea)
            {
                return unit.CurrentLocation!.Type == TerrainType.Ocean
                    ? new List<int> { unit.CurrentLocation.Island }
                    : unit.CurrentLocation.Neighbours().Where(t => t.Type == TerrainType.Ocean).Select(t => t.Island)
                        .Distinct().ToList();
            }

            if (unit.CurrentLocation!.Type == TerrainType.Ocean)
            {
                return unit.CurrentLocation.Neighbours().Where(n => n.Type != TerrainType.Ocean)
                    .Select(n => n.Island).Distinct().ToList();
            }

            return new[] { unit.CurrentLocation.Island };
        }
    }
}