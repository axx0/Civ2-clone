using Civ2engine;

namespace Core.Tests.Governments;

public class RevolutionTests
{
    [Theory]
    [InlineData(4, true)]
    [InlineData(8, true)]
    [InlineData(5, false)]
    [InlineData(7, false)]
    public void OedoYearsComeEveryFourthTurn(int turn, bool expected) =>
        Assert.Equal(expected, RevolutionFunctions.IsOedoTurn(turn, 4, 0));

    [Fact]
    public void TheOffsetMovesTheOedoYears()
    {
        Assert.True(RevolutionFunctions.IsOedoTurn(5, 4, 1));
        Assert.False(RevolutionFunctions.IsOedoTurn(4, 4, 1));
    }

    [Theory]
    [InlineData(1, 4)] // a revolution three turns before the Oedo year
    [InlineData(3, 4)] // the turn before it: the shortest Anarchy
    [InlineData(4, 8)] // in an Oedo year the next one is four turns away
    [InlineData(5, 8)]
    public void AnarchyEndsInTheNextOedoYear(int startTurn, int expectedEnd) =>
        Assert.Equal(expectedEnd, RevolutionFunctions.EndOfAnarchy(startTurn, 4, 0, 5, false));

    [Fact]
    public void AnarchyLastsOneTurnWithTheStatueOfLiberty() =>
        Assert.Equal(6, RevolutionFunctions.EndOfAnarchy(5, 4, 0, 5, true));

    [Fact]
    public void AnarchyNeverLastsLongerThanTheMaximum() =>
        Assert.Equal(6, RevolutionFunctions.EndOfAnarchy(1, 10, 0, 5, false));
}
