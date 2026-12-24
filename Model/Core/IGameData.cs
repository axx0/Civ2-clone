namespace Model.Core;

public interface IGameData
{
    int DifficultyLevel { get; }
    int TurnNumber { get; }
    int StartingYear { get; set;  }
    int TurnYearIncrement { get; set; }
    int BarbarianActivity { get; }
    int NoPollutionSkulls { get; }
    int GlobalTempRiseOccured { get; }
    int NoOfTurnsOfPeace { get; }
    int[] CitiesBuiltSoFar { get; set; }
    /// <summary>Improvement ids of the wonders that were destroyed with their city. A destroyed wonder can't be built again.</summary>
    int[]? DestroyedWonders { get; }
}