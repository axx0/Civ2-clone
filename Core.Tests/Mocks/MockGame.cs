using Civ2engine;
using Civ2engine.Enums;
using Civ2engine.MapObjects;
using Model.Core;
using Model.Core.Cities;
using Model.Core.GameRules;
using Model.Core.Mapping;
using Model.Core.Player;

namespace Core.Tests.Mocks;

internal class MockGame : IGame
{
    public FastRandom Random { get; } = new(42);
    public Civilization GetPlayerCiv => throw new NotImplementedException();
    public IDictionary<int, TerrainImprovement> TerrainImprovements => throw new NotImplementedException();
    public IImprovementEncoder ImprovementEncoder { get; }
    public Rules Rules { get; set; }
    public Civilization GetActiveCiv => throw new NotImplementedException();
    public Options Options => throw new NotImplementedException();
    public Scenario ScenarioData => throw new NotImplementedException();
    public IPlayer ActivePlayer => Players[0];
    public IScriptEngine Script => throw new NotImplementedException();
    public TurnScheduler Scheduler { get; } = new();
    public IList<Map> Maps { get; init; }

    public IHistory History => throw new NotImplementedException();
    public Dictionary<string, List<string>?> CityNames => throw new NotImplementedException();
    public Dictionary<Civilization, int> CitiesBuiltSoFar { get; }
    public HashSet<int> DestroyedWonders { get; } = new();

    public void ConnectPlayer(IPlayer player) => throw new NotImplementedException();
    public string Order2String(int unitOrder) => throw new NotImplementedException();
    public bool ChooseNextUnitCalled { get; private set; }
    public void ChooseNextUnit()
    {
        ChooseNextUnitCalled = true;
    }
    public bool ProcessEndOfTurn() => throw new NotImplementedException();
    public void ChoseNextCiv() => throw new NotImplementedException();

    public void UpdateTiles(IList<Tile> tiles)
    {

    }

    public double MaxDistance => throw new NotImplementedException();

    public int DifficultyLevel
    {
        get => throw new NotImplementedException();
        set => throw new NotImplementedException();
    }

    public IGameDate Date => throw new NotImplementedException();
    public int TurnNumber
    {
        get => throw new NotImplementedException();
        set => throw new NotImplementedException();
    }

    public List<City> AllCities => throw new NotImplementedException();
    public IPlayer[] Players { get; set; }

    public int PollutionSkulls => throw new NotImplementedException();
    public int GlobalTempRiseOccured => throw new NotImplementedException();
    public int NoOfTurnsOfPeace => throw new NotImplementedException();
    public int BarbarianActivity => throw new NotImplementedException();
    public int NoMaps => throw new NotImplementedException();
    public List<Civilization> AllCivilizations { get; set; }

    public void SetHumanPlayer(int playerCivId) => throw new NotImplementedException();
    public void StartPlayerTurn(IPlayer activePlayer) => throw new NotImplementedException();
    public void StartNextTurn() => throw new NotImplementedException();
    public string GetRealmName(int government) => throw new NotImplementedException();
}
