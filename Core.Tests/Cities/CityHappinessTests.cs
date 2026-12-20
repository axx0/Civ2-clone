using Civ2engine;
using Model.Constants;
using Model.Core;
using Model.Core.Cities;
using Model.Core.GameRules;
using Model.Core.Mapping;
using Moq;

namespace Core.Tests.Cities;

public class CityHappinessTests
{
    private const int Temple = 1, Cathedral = 2, Oracle = 3, HangingGardens = 4, Michelangelo = 5, Bach = 6, Shakespeare = 7;
    private const int Mysticism = 3, Railroad = 5;

    private readonly Rules _rules = new();
    private readonly Civilization _civ = new() { Id = 1, Government = 1, Advances = new bool[10] };
    private readonly Mock<IGame> _game = new();
    private readonly Map _map = new(true, 0) { XDim = 4, YDim = 4 };

    public CityHappinessTests()
    {
        _map.Tile = new Tile[4, 4];
        _rules.Improvements = new[]
        {
            new Improvement { Name = "Nothing" },
            Building("Temple",
                new HappinessEffect { Effect = Effects.ContentFace, Value = 1 },
                new HappinessEffect { Effect = Effects.ContentFace, Value = 1, Tech = Mysticism }),
            Building("Cathedral",
                new HappinessEffect { Effect = Effects.ContentFace, Value = 3 },
                new HappinessEffect { Effect = Effects.ContentFace, Value = -1, Government = 3 }),
            Wonder("Oracle", new HappinessEffect { Effect = Effects.ContentFace, Doubles = Temple, AllCities = true }),
            Wonder("Hanging Gardens", new HappinessEffect { Effect = Effects.HappyFace, Value = 1, AllCities = true },
                new HappinessEffect { Effect = Effects.HappyFace, Value = 2 }),
            Wonder("Michelangelo's Chapel", new HappinessEffect { Effect = Effects.ContentFace, Provides = Cathedral, AllCities = true }),
            Wonder("J.S. Bach's Cathedral", new HappinessEffect { Effect = Effects.ContentFace, Value = 2, AllCities = true }),
            Wonder("Shakespeare's Theatre", new HappinessEffect { Effect = Effects.NoUnhappy, Value = 1 }),
        };
        _rules.Improvements[HangingGardens].ExpiresAt = Railroad;
        _game.Setup(g => g.Rules).Returns(_rules);
        _game.Setup(g => g.DifficultyLevel).Returns(0);
        _game.Setup(g => g.Maps).Returns(new List<Map> { _map });
    }

    private static Improvement Building(string name, params HappinessEffect[] effects)
    {
        var improvement = new Improvement { Name = name };
        improvement.HappinessEffects.AddRange(effects);
        return improvement;
    }

    private static Improvement Wonder(string name, params HappinessEffect[] effects)
    {
        var improvement = Building(name, effects);
        improvement.IsWonder = true;
        return improvement;
    }

    /// <summary>A Chieftain city of size 9: 3 unhappy citizens before anything else</summary>
    private City NewCity(params int[] improvements) => NewCityOfSize(9, improvements);

    /// <summary>Every citizen works a tile (the city square is one more), so there are no specialists</summary>
    private City NewCityOfSize(int size, params int[] improvements)
    {
        var city = new City { Owner = _civ, Size = size };
        for (var i = 0; i < size + 1; i++) city.WorkedTiles.Add(null!);
        foreach (var index in improvements) city.OrderedImprovements.Add(index, _rules.Improvements[index]);
        return city;
    }

    [Fact]
    public void NoBuildingsLeavesTheBaseUnhappiness()
    {
        var city = NewCity();

        Assert.Equal(3, city.GetMoods(_game.Object).Unhappy);
    }

    [Fact]
    public void TempleMakesOneContentAndTwoWithMysticism()
    {
        var city = NewCity(Temple);
        Assert.Equal(2, city.GetMoods(_game.Object).Unhappy);

        _civ.Advances[Mysticism] = true;

        Assert.Equal(1, city.GetMoods(_game.Object).Unhappy);
    }

    [Fact]
    public void OracleDoublesTemplesInAllCitiesOfTheOwner()
    {
        var city = NewCity(Temple);
        _civ.Advances[Mysticism] = true;
        NewCity(Oracle);

        Assert.Equal(0, city.GetMoods(_game.Object).Unhappy); // 2 doubled to 4 covers all 3
    }

    [Fact]
    public void CathedralIsWorthOneLessUnderCommunism()
    {
        var city = NewCity(Cathedral);
        Assert.Equal(0, city.GetMoods(_game.Object).Unhappy);

        _civ.Government = 3;
        var bigCity = NewCityOfSize(12, Cathedral); // 6 unhappy before the cathedral

        Assert.Equal(4, bigCity.GetMoods(_game.Object).Unhappy);
    }

    [Fact]
    public void MichelangelosChapelGivesEveryCityACathedral()
    {
        var city = NewCity();
        NewCity(Michelangelo);

        Assert.Equal(0, city.GetMoods(_game.Object).Unhappy);
    }

    [Fact]
    public void HangingGardensMakeOneHappyEverywhereAndThreeInItsOwnCity()
    {
        var city = NewCity();
        var host = NewCity(HangingGardens);

        Assert.Equal(1, city.GetMoods(_game.Object).Happy);
        Assert.Equal(3, host.GetMoods(_game.Object).Happy);
    }

    [Fact]
    public void HangingGardensStopWorkingWhenObsolete()
    {
        var city = NewCity();
        NewCity(HangingGardens);
        _civ.Advances[Railroad] = true;

        Assert.Equal(0, city.GetMoods(_game.Object).Happy);
    }

    [Fact]
    public void BachMakesTwoCitizensContentInEveryCity()
    {
        var city = NewCity();
        NewCity(Bach);

        Assert.Equal(1, city.GetMoods(_game.Object).Unhappy);
    }

    [Fact]
    public void ShakespearesTheatreOnlyHelpsItsOwnCity()
    {
        var city = NewCity();
        var host = NewCity(Shakespeare);

        Assert.Equal(3, city.GetMoods(_game.Object).Unhappy);
        Assert.Equal(0, host.GetMoods(_game.Object).Unhappy);
    }
}
