using Civ2engine;
using Civ2engine.MapObjects;
using Model.Core;
using Model.Core.GameRules;
using Model.Core.Mapping;

namespace Core.Tests.MapGeneration;

public class MapGeneratorTests
{
    private static Terrain[] MakeTerrains() => Enum.GetValues<TerrainType>()
        .OrderBy(t => (int)t)
        .Select(t => new Terrain { Type = t, Name = t.ToString(), Specials = [] })
        .ToArray();

    private static Map Generate(int landform = 1, int climate = 1, int temperature = 1, int age = 1, int seed = 12345)
    {
        var config = new GameInitializationConfig
        {
            Random = new FastRandom(seed),
            WorldSize = [60, 100],
            NumberOfCivs = 3,
            PropLand = 1,
            Landform = landform,
            Climate = climate,
            Temperature = temperature,
            Age = age,
            ResourceSeed = 7,
            Rules = new Rules { Terrains = new List<Terrain[]> { MakeTerrains() } }
        };
        return MapGenerator.GenerateMap(config).Result[0];
    }

    private static List<Tile> AllTiles(Map map) => map.Tile.Cast<Tile>().ToList();

    [Fact]
    public void LandHasManyKindsOfTerrain()
    {
        var map = Generate();

        var landTypes = AllTiles(map).Where(t => t.Type != TerrainType.Ocean).Select(t => t.Type).Distinct().ToList();

        Assert.Contains(TerrainType.Mountains, landTypes);
        Assert.Contains(TerrainType.Hills, landTypes);
        Assert.Contains(TerrainType.Glacier, landTypes);
        Assert.True(landTypes.Count >= 6, $"Only {landTypes.Count} kinds of land terrain");
    }

    [Fact]
    public void RiversAreOnlyOnPlacesWhereTheyCanBe()
    {
        var map = Generate();

        var rivers = AllTiles(map).Where(t => t.River).ToList();

        Assert.NotEmpty(rivers);
        Assert.All(rivers, t => Assert.DoesNotContain(t.Type, new[] { TerrainType.Ocean, TerrainType.Mountains, TerrainType.Glacier }));
    }

    [Fact]
    public void EveryRiverTileConnectsToWaterOrAnotherRiverTile()
    {
        var map = Generate();

        foreach (var tile in AllTiles(map).Where(t => t.River))
        {
            Assert.Contains(map.DirectNeighbours(tile), n => n.River || n.Type == TerrainType.Ocean);
        }
    }

    [Fact]
    public void WetWorldsHaveMoreRiversThanArid()
    {
        var arid = AllTiles(Generate(climate: 0)).Count(t => t.River);
        var wet = AllTiles(Generate(climate: 2)).Count(t => t.River);

        Assert.True(wet > arid, $"wet {wet}, arid {arid}");
    }

    [Fact]
    public void CoolWorldsHaveMorePolarTerrainThanWarm()
    {
        int Polar(Map map) => AllTiles(map).Count(t => t.Type is TerrainType.Tundra or TerrainType.Glacier);

        Assert.True(Polar(Generate(temperature: 0)) > Polar(Generate(temperature: 2)));
    }

    [Fact]
    public void YoungWorldsHaveMoreMountainsThanOld()
    {
        int Mountains(Map map) => AllTiles(map).Count(t => t.Type == TerrainType.Mountains);

        Assert.True(Mountains(Generate(age: 0)) > Mountains(Generate(age: 2)));
    }

    [Fact]
    public void GoodyHutsAreOnlyOnLand()
    {
        var map = Generate();

        var huts = AllTiles(map).Where(t => t.HasGoodyHut).ToList();

        Assert.NotEmpty(huts);
        Assert.All(huts, t => Assert.NotEqual(TerrainType.Ocean, t.Type));
    }

    [Fact]
    public void LakesAreSeparateBodiesOfWater()
    {
        var map = Generate(age: 2);

        var seaIsland = AllTiles(map).First(t => t.Type == TerrainType.Ocean).Island;
        var oceanIds = AllTiles(map).Where(t => t.Type == TerrainType.Ocean).Select(t => t.Island).Distinct().ToList();

        Assert.True(oceanIds.Count > 1, "Expected lakes with their own ids besides the sea");
        Assert.All(AllTiles(map).Where(t => t.Type != TerrainType.Ocean && t.Type != TerrainType.Glacier),
            t => Assert.True(t.Island > 0));
        Assert.True(seaIsland >= 0);
    }

    [Fact]
    public void SameSettingsGiveTheSameWorld()
    {
        string Describe(Map map) => string.Concat(AllTiles(map).Select(t => (t.River ? "r" : "") + (int)t.Type + ","));

        Assert.Equal(Describe(Generate(seed: 99)), Describe(Generate(seed: 99)));
    }
}
