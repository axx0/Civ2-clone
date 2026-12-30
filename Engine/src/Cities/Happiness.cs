using System;

namespace Civ2engine;

/// <summary>
/// Governments in the order the original game numbers them (used by the empire size formula).
/// </summary>
public enum HappinessGovernment
{
    Anarchy = 0,
    Despotism = 1,
    Monarchy = 2,
    Communism = 3,
    Fundamentalism = 4,
    Republic = 5,
    Democracy = 6
}

/// <summary>
/// Everything the happiness of one city depends on, already worked out by the caller
/// (what a building is worth with the technologies known, how many units count, ...).
/// </summary>
public record HappinessInput
{
    public int Size { get; init; }

    /// <summary>Entertainers, taxmen and scientists: they are not workers and have no mood.</summary>
    public int Specialists { get; init; }

    /// <summary>0 (Chieftain) to 5 (Deity)</summary>
    public int DifficultyLevel { get; init; }

    /// <summary>Cosmic: city size for first unhappiness at Chieftain level</summary>
    public int CitySizeFirstUnhappyChieftain { get; init; } = 7;

    /// <summary>Cosmic: riot factor based on number of cities</summary>
    public int RiotFactor { get; init; } = 14;

    /// <summary>Map area of 6000 or more</summary>
    public bool LargeMap { get; init; }

    public HappinessGovernment Government { get; init; } = HappinessGovernment.Despotism;

    /// <summary>Number of cities the civ owns</summary>
    public int NumberOfCities { get; init; } = 1;

    /// <summary>Position of the city in the civ's list of cities, from 0</summary>
    public int CityIndex { get; init; }

    /// <summary>Luxury produced in the city (entertainers included, multipliers applied)</summary>
    public int Luxury { get; init; }

    /// <summary>Citizens made content by buildings (temple, colosseum, cathedral), worth what the technologies known make them</summary>
    public int BuildingContent { get; init; }

    /// <summary>Citizens made happy by buildings (courthouse under Democracy)</summary>
    public int BuildingHappy { get; init; }

    /// <summary>Military units in the city (only as many as <see cref="MartialLawMaxUnits"/> count for martial law)</summary>
    public int MartialLawUnits { get; init; }

    /// <summary>
    /// Unhappy citizens each unit makes content (the government's MartialLawPerUnit effect).
    /// Not set: 1 under Anarchy, Despotism and Monarchy, 2 under Communism and none under the others.
    /// </summary>
    public int? MartialLawPerUnit { get; init; }

    /// <summary>How many units count for martial law (the government's MartialLawMaxUnits effect). Not set: 3.</summary>
    public int? MartialLawMaxUnits { get; init; }

    /// <summary>Citizens made unhappy by units outside (Republic, Democracy), police station and women's suffrage already counted</summary>
    public int UnhappyFromUnitsAbroad { get; init; }

    /// <summary>Happy citizens from Hanging Gardens and Cure for Cancer</summary>
    public int WonderHappy { get; init; }

    /// <summary>Shakespeare's Theatre in this city: nobody is unhappy</summary>
    public bool ShakespearesTheatre { get; init; }

    /// <summary>Citizens made content by J.S. Bach's Cathedral</summary>
    public int BachContent { get; init; }
}

/// <summary>
/// The moods of the citizens of a city. Happy + Content + Unhappy + Angry + Specialists = size.
/// </summary>
public record CityMoods(int Size, int Happy, int Content, int Unhappy, int Angry, int Specialists)
{
    /// <summary>Unhappy and angry citizens outnumber the happy ones</summary>
    public bool IsDisorder => Unhappy + Angry > Happy;

    /// <summary>At least half the citizens happy, nobody unhappy or angry, and a city of size 3 or more</summary>
    public bool IsCelebrating => Size >= 3 && Unhappy == 0 && Angry == 0 && Happy * 2 >= Size;
}

public static class Happiness
{
    private const int DefaultMartialLawMaxUnits = 3;

    private struct Moods
    {
        public int Happy, Content, Unhappy, Angry;
    }

    public static CityMoods Calculate(HappinessInput input)
    {
        var size = Math.Max(0, input.Size);
        var specialists = Math.Clamp(input.Specialists, 0, size);

        var moods = StartingMoods(input, size);

        // Specialists leave first from the unhappiest citizens
        for (var i = 0; i < specialists; i++)
        {
            if (moods.Angry > 0) moods.Angry--;
            else if (moods.Unhappy > 0) moods.Unhappy--;
            else if (moods.Content > 0) moods.Content--;
            else if (moods.Happy > 0) moods.Happy--;
        }

        // 1. Luxury: 2 luxuries raise one citizen a level
        ApplyLuxury(ref moods, input.Luxury / 2);

        // 2. Buildings
        MakeContent(ref moods, input.BuildingContent);
        MakeHappier(ref moods, input.BuildingHappy);

        // 3. Government and units
        switch (input.Government)
        {
            case HappinessGovernment.Fundamentalism:
                moods.Content += moods.Unhappy + moods.Angry;
                moods.Unhappy = moods.Angry = 0;
                break;
            case HappinessGovernment.Republic:
            case HappinessGovernment.Democracy:
                MakeUnhappy(ref moods, input.UnhappyFromUnitsAbroad);
                break;
        }

        // Martial law: only the governments that have it make citizens content with their units
        var maxUnits = input.MartialLawMaxUnits ?? DefaultMartialLawMaxUnits;
        MakeContent(ref moods, Math.Min(Math.Max(0, input.MartialLawUnits), Math.Max(0, maxUnits)) * MartialLawPerUnit(input));

        // 4. Wonders
        MakeHappier(ref moods, input.WonderHappy);
        if (input.ShakespearesTheatre)
        {
            moods.Content += moods.Unhappy + moods.Angry;
            moods.Unhappy = moods.Angry = 0;
        }
        MakeContent(ref moods, input.BachContent);

        return new CityMoods(size, moods.Happy, moods.Content, moods.Unhappy, moods.Angry, specialists);
    }

    private static int MartialLawPerUnit(HappinessInput input) => Math.Max(0, input.MartialLawPerUnit ?? input.Government switch
    {
        HappinessGovernment.Communism => 2,
        HappinessGovernment.Anarchy or HappinessGovernment.Despotism or HappinessGovernment.Monarchy => 1,
        _ => 0
    });

    /// <summary>
    /// Citizens that are unhappy before anything else is done, from the size of the city and of the empire.
    /// </summary>
    public static int BaseUnhappiness(HappinessInput input)
    {
        var baseUnhappiness = input.Size - 1 -
                              (input.CitySizeFirstUnhappyChieftain - input.DifficultyLevel - 2);
        return baseUnhappiness + UnhappinessFromEmpireSize(input);
    }

    /// <summary>
    /// Extra unhappy citizens from the number of cities. Cities that are in the way of a step get one more.
    /// </summary>
    public static int UnhappinessFromEmpireSize(HappinessInput input)
    {
        if (input.Government == HappinessGovernment.Communism) return 0;

        var riotFactor = input.RiotFactor - 2 * input.DifficultyLevel + (input.LargeMap ? 2 : 0);
        var governmentFactor = (int)input.Government / 2 + 2;
        var citiesWithoutUnhappiness = governmentFactor * riotFactor / 2;
        if (citiesWithoutUnhappiness <= 0) return 0;

        var extra = (input.NumberOfCities - citiesWithoutUnhappiness +
                     input.CityIndex % citiesWithoutUnhappiness) / citiesWithoutUnhappiness;
        return Math.Max(0, extra);
    }

    private static Moods StartingMoods(HappinessInput input, int size)
    {
        var unhappy = BaseUnhappiness(input);

        // More unhappiness than citizens: the surplus makes the unhappy ones angry
        var angry = Math.Clamp(unhappy - size, 0, size);
        var unhappyIncludingAngry = Math.Clamp(unhappy, 0, size);
        return new Moods
        {
            Angry = angry,
            Unhappy = unhappyIncludingAngry - angry,
            Content = size - unhappyIncludingAngry,
            Happy = 0
        };
    }

    /// <summary>
    /// Each 2 luxuries: a content citizen becomes happy; when there are none, an angry one becomes happy
    /// (the wiki: luxuries convert angry citizens directly to happy), else an unhappy one becomes content.
    /// </summary>
    private static void ApplyLuxury(ref Moods moods, int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            if (moods.Content > 0) { moods.Content--; moods.Happy++; }
            else if (moods.Angry > 0) { moods.Angry--; moods.Happy++; }
            else if (moods.Unhappy > 0) { moods.Unhappy--; moods.Content++; }
            else return;
        }
    }

    // Each step raises one citizen one level

    private static void MakeHappier(ref Moods moods, int count)
    {
        for (var i = 0; i < count; i++)
        {
            if (moods.Content > 0) { moods.Content--; moods.Happy++; }
            else if (moods.Unhappy > 0) { moods.Unhappy--; moods.Content++; }
            else if (moods.Angry > 0) { moods.Angry--; moods.Unhappy++; }
            else return;
        }
    }

    /// <summary>Makes unhappy citizens content (angry ones become unhappy when there are no others)</summary>
    private static void MakeContent(ref Moods moods, int count)
    {
        for (var i = 0; i < count; i++)
        {
            if (moods.Unhappy > 0) { moods.Unhappy--; moods.Content++; }
            else if (moods.Angry > 0) { moods.Angry--; moods.Unhappy++; }
            else return;
        }
    }

    private static void MakeUnhappy(ref Moods moods, int count)
    {
        for (var i = 0; i < count; i++)
        {
            if (moods.Content > 0) { moods.Content--; moods.Unhappy++; }
            else if (moods.Unhappy > 0) { moods.Unhappy--; moods.Angry++; }
            else if (moods.Happy > 0) { moods.Happy--; moods.Unhappy++; }
            else return;
        }
    }
}
