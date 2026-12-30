using Civ2engine;

namespace Core.Tests.Cities;

public class HappinessTests
{
    private static CityMoods Calc(HappinessInput input) => Happiness.Calculate(input);

    [Theory]
    [InlineData(0, 6, 0)] // Chieftain: 6 content
    [InlineData(0, 7, 1)]
    [InlineData(3, 3, 0)] // King: 3 content
    [InlineData(3, 4, 1)]
    [InlineData(5, 1, 0)] // Deity: 1 content
    [InlineData(5, 2, 1)]
    public void BaseContentDependsOnDifficulty(int difficulty, int size, int unhappy)
    {
        var moods = Calc(new HappinessInput { Size = size, DifficultyLevel = difficulty });

        Assert.Equal(unhappy, moods.Unhappy);
        Assert.Equal(size - unhappy, moods.Content);
        Assert.Equal(0, moods.Happy);
    }

    [Fact]
    public void EmpireSizeAddsUnhappinessOnlyToCitiesInTheWay()
    {
        // Despotism at Deity: 4 cities fit; with 5 every 4th city (index 3) gets one more unhappy citizen
        var common = new HappinessInput { Size = 1, DifficultyLevel = 5, NumberOfCities = 5 };

        Assert.Equal(1, Calc(common with { CityIndex = 3 }).Unhappy);
        Assert.Equal(0, Calc(common with { CityIndex = 0 }).Unhappy);
    }

    [Fact]
    public void EmpireSizeIsLargerOnLargeMaps()
    {
        var input = new HappinessInput { Size = 1, DifficultyLevel = 5, NumberOfCities = 5, CityIndex = 3, LargeMap = true };

        Assert.Equal(0, Calc(input).Unhappy);
    }

    [Fact]
    public void CommunismHasNoEmpireSizeUnhappiness()
    {
        var input = new HappinessInput
        {
            Size = 1, DifficultyLevel = 5, NumberOfCities = 50, CityIndex = 3, Government = HappinessGovernment.Communism
        };

        Assert.Equal(0, Calc(input).Unhappy);
    }

    [Fact]
    public void MoreUnhappinessThanCitizensMakesCitizensAngry()
    {
        // Despotism at Deity, 12 cities, city index 3: 2 extra from the empire plus 1 from the size
        var moods = Calc(new HappinessInput { Size = 2, DifficultyLevel = 5, NumberOfCities = 12, CityIndex = 3 });

        Assert.Equal(1, moods.Angry);
        Assert.Equal(1, moods.Unhappy);
        Assert.Equal(0, moods.Content);
    }

    [Fact]
    public void LuxuryMakesContentCitizensHappy()
    {
        var moods = Calc(new HappinessInput { Size = 4, Luxury = 4 });

        Assert.Equal(2, moods.Happy);
        Assert.Equal(2, moods.Content);
    }

    [Fact]
    public void LuxuryWithoutContentCitizensMakesUnhappyOnesContentFirst()
    {
        // Deity, size 4: 3 unhappy and 1 content
        var moods = Calc(new HappinessInput { Size = 4, DifficultyLevel = 5, Luxury = 4 });

        Assert.Equal(1, moods.Happy);
        Assert.Equal(1, moods.Content);
        Assert.Equal(2, moods.Unhappy);
    }

    [Fact]
    public void LuxuryMakesAngryCitizensHappyWhenNobodyIsContent()
    {
        var moods = Calc(new HappinessInput
            { Size = 2, DifficultyLevel = 5, NumberOfCities = 12, CityIndex = 3, Luxury = 2 });

        // Per the wiki an angry citizen becomes happy directly; the unhappy one stays
        Assert.Equal(1, moods.Happy);
        Assert.Equal(0, moods.Content);
        Assert.Equal(0, moods.Angry);
        Assert.Equal(1, moods.Unhappy);
    }

    [Fact]
    public void BuildingsMakeUnhappyCitizensContent()
    {
        var moods = Calc(new HappinessInput { Size = 9, BuildingContent = 2 });

        Assert.Equal(1, moods.Unhappy);
        Assert.Equal(8, moods.Content);
    }

    [Fact]
    public void MartialLawCountsUpToThreeUnits()
    {
        var moods = Calc(new HappinessInput { Size = 12, MartialLawUnits = 5 });

        Assert.Equal(3, moods.Unhappy);
    }

    [Fact]
    public void MartialLawIsDoubledUnderCommunism()
    {
        var moods = Calc(new HappinessInput { Size = 9, Government = HappinessGovernment.Communism, MartialLawUnits = 2 });

        Assert.Equal(0, moods.Unhappy);
    }

    [Fact]
    public void MartialLawUsesTheValuesOfTheGovernment()
    {
        // 5 units, but only 2 count, each makes 2 citizens content: 12 - 6 base content - 4 = 2 unhappy
        var moods = Calc(new HappinessInput { Size = 12, MartialLawUnits = 5, MartialLawPerUnit = 2, MartialLawMaxUnits = 2 });

        Assert.Equal(2, moods.Unhappy);
    }

    [Fact]
    public void MartialLawDoesNotWorkUnderRepublic()
    {
        var moods = Calc(new HappinessInput { Size = 9, Government = HappinessGovernment.Republic, MartialLawUnits = 3 });

        Assert.Equal(3, moods.Unhappy);
    }

    [Fact]
    public void UnitsAbroadMakeCitizensUnhappyUnderRepublic()
    {
        var moods = Calc(new HappinessInput
            { Size = 4, Government = HappinessGovernment.Republic, UnhappyFromUnitsAbroad = 2 });

        Assert.Equal(2, moods.Unhappy);
    }

    [Fact]
    public void FundamentalismHasNobodyUnhappy()
    {
        var moods = Calc(new HappinessInput { Size = 12, Government = HappinessGovernment.Fundamentalism });

        Assert.Equal(0, moods.Unhappy);
        Assert.Equal(12, moods.Content);
    }

    [Fact]
    public void ShakespearesTheatreMakesEveryoneContent()
    {
        var moods = Calc(new HappinessInput { Size = 12, ShakespearesTheatre = true });

        Assert.Equal(0, moods.Unhappy);
        Assert.Equal(12, moods.Content);
    }

    [Fact]
    public void SpecialistsAreTakenFromTheUnhappiestFirst()
    {
        // 8 citizens, 2 unhappy; 2 entertainers
        var moods = Calc(new HappinessInput { Size = 8, Specialists = 2 });

        Assert.Equal(0, moods.Unhappy);
        Assert.Equal(6, moods.Content);
        Assert.Equal(2, moods.Specialists);
    }

    [Fact]
    public void DisorderWhenUnhappyOutnumberHappy()
    {
        Assert.True(new CityMoods(8, 1, 4, 3, 0, 0).IsDisorder);
        Assert.False(new CityMoods(8, 3, 2, 3, 0, 0).IsDisorder);
        Assert.True(new CityMoods(8, 2, 2, 2, 2, 0).IsDisorder);
    }

    [Fact]
    public void CelebrationNeedsHalfHappyNobodyUnhappyAndSizeThree()
    {
        Assert.True(new CityMoods(4, 2, 2, 0, 0, 0).IsCelebrating);
        Assert.False(new CityMoods(4, 1, 3, 0, 0, 0).IsCelebrating);
        Assert.False(new CityMoods(4, 2, 1, 1, 0, 0).IsCelebrating);
        Assert.False(new CityMoods(2, 2, 0, 0, 0, 0).IsCelebrating);
    }
}
