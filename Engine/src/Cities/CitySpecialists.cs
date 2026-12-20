using System;
using System.Collections.Generic;
using System.Linq;
using Model.Core.Cities;

namespace Civ2engine;

/// <summary>
/// Specialists are the citizens that don't work a tile. <see cref="City.Specialists"/> says what each does.
/// </summary>
public static class CitySpecialists
{
    public const int EntertainerLuxury = 2;
    public const int TaxmanTax = 3;
    public const int ScientistScience = 3;

    /// <summary>Cities up to this size can only have entertainers</summary>
    public const int MaxSizeOnlyEntertainers = 4;

    /// <summary>Only this many specialists can be something other than entertainers</summary>
    public const int MaxChangeableSpecialists = 16;

    /// <summary>The city square is worked for free, so the citizens left over are the specialists</summary>
    public static int SpecialistCount(this City city) =>
        Math.Clamp(city.Size + 1 - city.WorkedTiles.Count, 0, city.Size);

    /// <summary>What each specialist of the city does; new ones are entertainers</summary>
    public static IReadOnlyList<SpecialistType> GetSpecialists(this City city)
    {
        var count = city.SpecialistCount();
        return Enumerable.Range(0, count)
            .Select(i => i < city.Specialists.Count ? city.Specialists[i] : SpecialistType.Entertainer)
            .ToList();
    }

    /// <summary>Makes the stored list as long as the number of specialists (new ones become entertainers)</summary>
    public static void SyncSpecialists(this City city)
    {
        var count = city.SpecialistCount();
        if (city.Specialists.Count > count) city.Specialists.RemoveRange(count, city.Specialists.Count - count);
        while (city.Specialists.Count < count) city.Specialists.Add(SpecialistType.Entertainer);
    }

    public static bool CanChangeSpecialist(this City city, int index) =>
        city.Size > MaxSizeOnlyEntertainers && index is >= 0 and < MaxChangeableSpecialists;

    /// <summary>Entertainer, then taxman, then scientist, then entertainer again</summary>
    public static bool CycleSpecialist(this City city, int index)
    {
        city.SyncSpecialists();
        if (index < 0 || index >= city.Specialists.Count) return false;

        if (!city.CanChangeSpecialist(index))
        {
            city.Specialists[index] = SpecialistType.Entertainer;
            return false;
        }

        city.Specialists[index] = city.Specialists[index] == SpecialistType.Scientist
            ? SpecialistType.Entertainer
            : city.Specialists[index] + 1;
        return true;
    }

    public static int CountSpecialists(this City city, SpecialistType type) =>
        city.GetSpecialists().Count(s => s == type);
}
