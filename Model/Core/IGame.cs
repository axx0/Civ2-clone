using Civ2engine;
using Civ2engine.Enums;
using Model.Core.Cities;
using Model.Core.GameRules;
using Model.Core.Mapping;
using Model.Core.Player;

namespace Model.Core;

public interface IGame
{
    FastRandom Random { get;  }
    Civilization GetPlayerCiv { get; }
    IDictionary<int,TerrainImprovement> TerrainImprovements { get; }
    IImprovementEncoder ImprovementEncoder { get; }
    Rules Rules { get; }
    Civilization GetActiveCiv { get; }
    Options Options { get; }
    Scenario ScenarioData { get; }
    
    IPlayer ActivePlayer { get; }
    IScriptEngine Script { get; }

    /// <summary>
    /// Runs turn processing (AI actions, next civ) step by step
    /// </summary>
    TurnScheduler Scheduler { get; }
    
    IList<Map> Maps { get; }
    IHistory History { get; }
    Dictionary<string, List<string>?> CityNames { get; }
    Dictionary<Civilization, int> CitiesBuiltSoFar { get; }
    /// <summary>Improvement ids of the wonders that were destroyed with their city. A destroyed wonder can't be built again.</summary>
    HashSet<int> DestroyedWonders { get; }

    void ConnectPlayer(IPlayer player);
    string Order2String(int unitOrder);
    void ChooseNextUnit();
    bool ProcessEndOfTurn();
    void ChoseNextCiv();
    void UpdateTiles(IList<Tile> tiles);
    double MaxDistance { get; }
    int DifficultyLevel { get; set; }
    IGameDate Date { get; }
    
    /// <summary>
    /// Starting a new game turn number is 1, but can still be set to 0.
    /// </summary>
    int TurnNumber { get; set; }
    IEnumerable<City> AllCities { get; }
    IPlayer[] Players { get; }
    int PollutionSkulls { get; }
    int GlobalTempRiseOccured { get; }
    int NoOfTurnsOfPeace { get; }
    int BarbarianActivity { get; }
    int NoMaps { get; }
    List<Civilization> AllCivilizations { get; }
    void SetHumanPlayer(int playerCivId);
    void StartPlayerTurn(IPlayer activePlayer);
    void StartNextTurn();
    string GetRealmName(int government);
}