using Civ2engine;
using Model.Core.Cities;

public class CityApi(City city, Game game)
{
    public City BaseCity { get; } = city;

    /// <summary>Number of happy citizens, worked out when asked</summary>
    public int numHappy => city.GetMoods(game).Happy;

    /// <summary>Number of unhappy citizens (angry ones included), worked out when asked</summary>
    public int numUnhappy
    {
        get
        {
            var moods = city.GetMoods(game);
            return moods.Unhappy + moods.Angry;
        }
    }
}