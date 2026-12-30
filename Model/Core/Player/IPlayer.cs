using Civ2engine;
using Civ2engine.Enums;
using Civ2engine.Events;
using Model.Core.Advances;
using Model.Core.Cities;
using Model.Core.GoodyHuts.Outcomes;
using Model.Core.Mapping;
using Model.Core.Production;
using Model.Core.Units;

namespace Model.Core.Player
{
    public interface IPlayer
    {
        Civilization Civilization { get; }
        Tile ActiveTile { get; set; }

        Unit? ActiveUnit { get; }
        
        List<Unit> WaitingList { get; }

        void CivilDisorder(City city);
        void OrderRestored(City city);
        void WeLoveTheKingStarted(City city);
        void WeLoveTheKingCanceled(City city);
        void CantMaintain(City city, Improvement cityImprovement);
        void SelectNewAdvance(List<Advance> researchPossibilities);
        
        void CantProduce(City city, IProductionOrder? newItem);
        
        void CityProductionComplete(City city);

        /// <summary>
        /// Another civilization has completed a wonder in one of its cities
        /// </summary>
        void ForeignWonderBuilt(City city, Improvement wonder);

        /// <summary>
        /// The owner of the Great Library was given an advance known by two other civilizations
        /// </summary>
        void AdvanceFromGreatLibrary(Improvement library, int advance);

        /// <summary>
        /// The population of the player's civilization now exceeds the milestone (100,000, 200,000... 1,000,000...)
        /// </summary>
        void PopulationMilestone(int milestone);

        /// <summary>
        /// Another civilization will complete a wonder at the next turn change
        /// </summary>
        void ForeignWonderAlmostBuilt(City city, Improvement wonder);

        /// <summary>
        /// A wonder showed the whole map to every civilization (Apollo Program). Told to every player, whoever built it; the
        /// tiles the players know are already updated.
        /// </summary>
        void MapRevealedByWonder(Improvement wonder);

        /// <summary>
        /// A wonder lost its effect because an advance was learned (told to every player, once)
        /// </summary>
        void WonderObsolete(Improvement wonder, int advance);

        /// <summary>
        /// A wonder (Leonardo's Workshop) replaced all the obsolete units of one type of this player with a newer type.
        /// The units already have the new type.
        /// </summary>
        void UnitsUpgraded(IReadOnlyList<Unit> units, UnitDefinition from, Improvement wonder);

        /// <summary>
        /// The city was building a unit type that became obsolete: its production was changed to the type that replaces it
        /// (the shields stay).
        /// </summary>
        void CityProductionUpgraded(City city, UnitDefinition from, UnitDefinition to);

        /// <summary>
        /// The player gets an advance of their choice at once (Darwin's Voyage). <paramref name="chosen"/> is called with the
        /// advance picked from the possibilities, which can be later (when the player has answered a dialog).
        /// </summary>
        void SelectFreeAdvance(List<Advance> possibilities, Action<Advance> chosen);

        /// <summary>
        /// The player chooses a new government (after Anarchy, or when a government's advance is learned in an Oedo year).
        /// <paramref name="chosen"/> is called with the index of the government, which can be later (when a dialog has been answered).
        /// </summary>
        void SelectGovernment(List<int> governments, Action<int> chosen);

        /// <summary>
        /// The government of the player's civilization has just been changed by its choice: the player is told (tax rates, newspaper)
        /// </summary>
        void GovernmentChanged();
        IInterfaceCommands Ui { get; }
        
        void NotifyImprovementEnabled(TerrainImprovement improvement, int level);
        void MapChanged(List<Tile> tiles);
        void WaitingAtEndOfTurn();
        void NotifyAdvanceResearched(int advance);
        void FoodShortage(City city);
        /// <summary>The city's food box is full but it can't grow until it has the improvement (Aqueduct, Sewer System)</summary>
        void CityGrowthHalted(City city, Improvement improvement);
        void CityDecrease(City city);
        void TurnStart(int turnNumber);

        /// <summary>
        /// Set current unit as active unit, and move it if the move parameter is true.
        ///  If the unit parameter is null, set ActiveUnit to null.
        /// </summary>
        /// <param name="unit"></param>
        /// <param name="move"></param>
        /// <returns></returns>
        void SetUnitActive(Unit? unit, bool move);
        void UnitLost(Unit unit, Unit? killedBy);

        /// <summary>
        /// A trireme (and what it carried) was lost because its turn ended at sea, not next to land
        /// </summary>
        void UnitLostAtSea(Unit unit);
        
        void UnitsLost(List<Unit> deadUnits, Unit? killedBy = null);

        /// <summary>
        /// Called on the player of the winning attacker when it has destroyed all the units of a stack
        /// </summary>
        void UnitsDestroyed(List<Unit> deadUnits, Unit killer);

        /// <summary>
        /// Called on the player of a unit that survived combat and has been promoted to veteran
        /// </summary>
        void UnitPromoted(Unit unit);
        
        /// <summary>
        /// Called to notify the player that a unit has moved.
        /// </summary>
        /// <param name="unit"></param>
        /// <param name="tileTo"></param>
        /// <param name="tileFrom"></param>
        void UnitMoved(Unit unit, Tile tileTo, Tile tileFrom);

        /// <summary>
        /// Called when a combat happens between two units that we can see, not necessarily our units
        /// </summary>
        /// <param name="combatEventArgs"></param>
        void CombatHappened(CombatEventArgs combatEventArgs);
        
        /// <summary>
        /// Called when a move order can't be followed and has been canceled.
        /// </summary>
        /// <param name="unit"></param>
        /// <param name="blockedReason"></param>
        void MoveBlocked(Unit unit, BlockedReason blockedReason);

        /// <summary>
        /// Called when a unit triggers a goody hut on the tile it moved to.
        /// </summary>
        void GoodyHutTriggered(Unit unit, GoodyHutOutcomeResult outcome);

        /// <summary>
        /// Called when there is a tech theft from a conquered city
        /// </summary>
        /// <param name="techs">The options to steal</param>
        void SelectTechFromConquest(List<Advance> techs);

        /// <summary>
        /// Notifies the player that the specified city has been lost. This method is invoked when control of the city is transferred to another player
        ///
        /// The city will already have been removed from the player's city list and ownership transferred.
        ///  Called before SelectTechFromConquest and CityCaptured
        /// </summary>
        /// <param name="city">The city that is lost.</param>
        /// <param name="goldPlundered">Gold taken from this player's treasury by the captor.</param>
        void CityLost(City city, int goldPlundered);

        /// <summary>
        /// Notifies the player that they have captured a city.
        ///  Ownership will already have been transferred.
        ///   Called after CityLost and SelectTechFromConquest
        /// </summary>
        /// <param name="city">The city that has been captured.</param>
        /// <param name="goldPlundered">Gold taken from the previous owner's treasury.</param>
        void CityCaptured(City city, int goldPlundered);

        /// <summary>
        /// Notifies the player that a civilization has been destroyed (it lost its last city).
        /// </summary>
        void CivDestroyed(Civilization destroyed, Civilization destroyer);
    }

    public interface IInterfaceCommands
    {
        void ShowDialog(string dialogKey);
        Tuple<string, int, List<bool>> ShowDialog(PopupBox popupBox, List<bool> checkBoxOptionStates = null);
        void SavePopup(string key, PopupBox popup);
    }
}