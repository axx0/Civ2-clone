using Civ2engine;
using Civ2engine.Enums;
using Civ2engine.Events;
using Civ2engine.MapObjects;
using Model.Core;
using Model.Core.Advances;
using Model.Core.Cities;
using Model.Core.GoodyHuts.Outcomes;
using Model.Core.Mapping;
using Model.Core.Player;
using Model.Core.Production;
using Model.Core.Units;

namespace Core.Tests.Mocks;

public class MockPlayer : IPlayer
{
    public MockPlayer(Civilization civ)
    {
        Civilization = civ;
    }

    public Civilization Civilization { get; }
    public Tile ActiveTile { get; set; }
    public Unit? ActiveUnit { get; set; }
    public List<Unit> WaitingList { get; } = new();

    public bool MoveBlockedCalled { get; private set; }
    public BlockedReason LastBlockedReason { get; private set; }

    public void CivilDisorder(City city)
    {
    }

    public void OrderRestored(City city)
    {
    }

    public void WeLoveTheKingStarted(City city)
    {
    }

    public void WeLoveTheKingCanceled(City city)
    {
    }

    public void CantMaintain(City city, Improvement cityImprovement)
    {
    }

    public void SelectNewAdvance(List<Advance> researchPossibilities)
    {
    }

    public void CantProduce(City city, IProductionOrder? newItem)
    {
    }

    public void CityProductionComplete(City city)
    {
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

    public IInterfaceCommands Ui { get; set; }

    public void NotifyImprovementEnabled(TerrainImprovement improvement, int level)
    {
    }

    public void MapChanged(List<Tile> tiles)
    {
    }

    public void WaitingAtEndOfTurn()
    {
    }

    public void NotifyAdvanceResearched(int advance)
    {
    }

    public void FoodShortage(City city)
    {
    }

    public void CityGrowthHalted(City city, Improvement improvement)
    {
    }

    public void CityDecrease(City city)
    {
    }

    public void TurnStart(int turnNumber)
    {
    }

    public void SetUnitActive(Unit? unit, bool move)
    {
        ActiveUnit = unit;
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
    }

    public void SelectGovernment(List<int> governments, Action<int> chosen)
    {
    }

    public void GovernmentChanged()
    {
    }

    public void UnitPromoted(Unit unit)
    {
    }

    public void UnitLost(Unit unit, Unit? killedBy)
    {
    }

    public void UnitsLost(List<Unit> deadUnits, Unit? killedBy)
    {
    }

    public void UnitsDestroyed(List<Unit> deadUnits, Unit killer)
    {
    }

    public void UnitMoved(Unit unit, Tile tileTo, Tile tileFrom)
    {
    }

    public void CombatHappened(CombatEventArgs combatEventArgs)
    {
    }

    public void MoveBlocked(Unit unit, BlockedReason blockedReason)
    {
        MoveBlockedCalled = true;
        LastBlockedReason = blockedReason;
    }

    public void GoodyHutTriggered(Unit unit, GoodyHutOutcomeResult outcome)
    {
    }

    public void SelectTechFromConquest(List<Advance> techs)
    {
    }

    public void CivDestroyed(Civilization destroyed, Civilization destroyer)
    {
    }

    public void CityLost(City city, int goldPlundered)
    {
    }

    public void CityCaptured(City city, int goldPlundered)
    {
    }
}
