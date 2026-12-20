using Civ2engine;
using Model.Constants;
using Model.Core;
using Model.Core.Cities;

namespace Core.Tests.Cities;

public class CitySpecialistsTests
{
    private readonly Civilization _civ = new() { Id = 1, Government = 1, Advances = new bool[10] };

    /// <summary>A city where every citizen works a tile except the given number of specialists</summary>
    private City NewCity(int size, int specialists)
    {
        var city = new City { Owner = _civ, Size = size };
        for (var i = 0; i < size + 1 - specialists; i++) city.WorkedTiles.Add(null!);
        return city;
    }

    [Fact]
    public void SpecialistsAreTheCitizensNotWorkingATile()
    {
        var city = NewCity(6, 2);

        Assert.Equal(2, city.SpecialistCount());
        Assert.All(city.GetSpecialists(), s => Assert.Equal(SpecialistType.Entertainer, s));
    }

    [Fact]
    public void ClickingCyclesEntertainerTaxmanScientist()
    {
        var city = NewCity(6, 2);

        Assert.True(city.CycleSpecialist(0));
        Assert.Equal(SpecialistType.Taxman, city.GetSpecialists()[0]);
        city.CycleSpecialist(0);
        Assert.Equal(SpecialistType.Scientist, city.GetSpecialists()[0]);
        city.CycleSpecialist(0);
        Assert.Equal(SpecialistType.Entertainer, city.GetSpecialists()[0]);
        Assert.Equal(SpecialistType.Entertainer, city.GetSpecialists()[1]);
    }

    [Fact]
    public void SmallCitiesOnlyHaveEntertainers()
    {
        var city = NewCity(4, 1);

        Assert.False(city.CycleSpecialist(0));
        Assert.Equal(SpecialistType.Entertainer, city.GetSpecialists()[0]);
    }

    [Fact]
    public void OnlyTheFirstSixteenSpecialistsCanChange()
    {
        var city = NewCity(20, 18);

        Assert.True(city.CycleSpecialist(15));
        Assert.False(city.CycleSpecialist(16));
        Assert.Equal(SpecialistType.Entertainer, city.GetSpecialists()[16]);
    }

    [Fact]
    public void StoredKindsFollowTheNumberOfSpecialists()
    {
        var city = NewCity(8, 3);
        city.Specialists = [SpecialistType.Taxman, SpecialistType.Scientist, SpecialistType.Taxman];

        city.WorkedTiles.Add(null!); // one specialist starts working
        city.SyncSpecialists();

        Assert.Equal(new[] { SpecialistType.Taxman, SpecialistType.Scientist }, city.Specialists);

        city.WorkedTiles.Clear();
        for (var i = 0; i < 5; i++) city.WorkedTiles.Add(null!); // 4 citizens don't work
        city.SyncSpecialists();

        Assert.Equal(
            new[] { SpecialistType.Taxman, SpecialistType.Scientist, SpecialistType.Entertainer, SpecialistType.Entertainer },
            city.Specialists);
    }

    [Fact]
    public void SpecialistsAddLuxuryTaxAndScience()
    {
        var city = NewCity(8, 3);
        city.Specialists = [SpecialistType.Entertainer, SpecialistType.Taxman, SpecialistType.Scientist];

        Assert.Equal(2, city.GetLuxury());
        Assert.Equal(3, city.GetTax());
        Assert.Equal(3, city.GetScience());
    }

    [Fact]
    public void BuildingsMultiplyWhatSpecialistsProduce()
    {
        var city = NewCity(8, 2);
        city.Specialists = [SpecialistType.Entertainer, SpecialistType.Entertainer];
        var marketplace = new Improvement { Name = "Marketplace" };
        marketplace.Effects.Add(Effects.LuxMultiplier, 50);
        city.OrderedImprovements.Add(5, marketplace);

        Assert.Equal(6, city.GetLuxury()); // (2 + 2) * 1.5
    }
}
