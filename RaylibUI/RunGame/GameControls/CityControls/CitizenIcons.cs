using Civ2engine;
using Model.Core;
using Model.Core.Cities;

namespace RaylibUI.RunGame.GameControls.CityControls;

/// <summary>
/// Which icon of the "people" picture set each citizen of a city gets: happy, content, unhappy and angry
/// workers first, then the specialists. Shared by the city window and the advisors.
/// </summary>
public static class CitizenIcons
{
    /// <summary>Icons of the "people" set per epoch: happy 0-1, content 2-3, unhappy 4-5, angry 6-7, entertainer 8, taxman 9, scientist 10</summary>
    public const int IconsPerEpoch = 11;

    private const int FirstSpecialistIcon = 8;

    /// <summary>
    /// Icon (index within the epoch's icons) for every citizen of the city, as the moods are now.
    /// </summary>
    /// <param name="specialistsStart">Index of the first specialist in the row</param>
    public static int[] For(City city, IGame game, out int specialistsStart)
    {
        var moods = city.GetMoods(game);
        var specialists = city.GetSpecialists();

        specialistsStart = city.Size - specialists.Count;
        var icons = new int[city.Size];

        // Happy, content, unhappy, angry: the first icon of each pair
        var moodIcons = new[] { 0, 2, 4, 6 };
        var moodCounts = new[] { moods.Happy, moods.Content, moods.Unhappy, moods.Angry };
        var mood = 0;
        var shown = 0;
        for (var i = 0; i < city.Size; i++)
        {
            if (i >= specialistsStart)
            {
                icons[i] = FirstSpecialistIcon + (int)specialists[i - specialistsStart] - 1;
                continue;
            }

            while (mood < moodCounts.Length - 1 && shown >= moodCounts[mood])
            {
                mood++;
                shown = 0;
            }

            shown++;
            icons[i] = moodIcons[mood] + i % 2; // alternate men and women
        }

        return icons;
    }
}
