using Civ2engine;
using Civ2engine.IO;
using Model;
using Model.Controls;
using Raylib_CSharp.Colors;
using RaylibUI.BasicTypes;
using RaylibUI.RunGame.GameControls.CityControls;
using RaylibUtils;

namespace RaylibUI.RunGame.GameControls.Advisors;

public class AttitudeAdvisorWindow : AdvisorWindow
{
    /// <summary>Distance from the start of one citizen icon to the next, until the row gets too full</summary>
    private const int MaxIconSpacing = 28;

    /// <summary>Space for the row of citizens, right of the city name</summary>
    private const int CitizensWidth = 335;

    private static readonly Color DisorderTextColour = new(243, 0, 0, 255);

    public AttitudeAdvisorWindow(GameScreen gameScreen)
        : base(gameScreen, "attitudeAdvisor", Labels.For(LabelIndex.ATTITUDEADVISOR))
    {
        List<ListboxGroup> groups = [];
        for (var i = 0; i < Civ.Cities.Count; i++)
        {
            var city = Civ.Cities[i];
            var cityImgWidth = Images.GetImageWidth(ImageUtils.GetCityImage(Active, Civ, city, city.Size).Image, Active);

            List<ListboxGroupElement> lists =
            [
                new ListboxGroupElement { Image = new DialogCity(city), Xoffset = (i % 2 == 0) ? cityImgWidth : 0 },
                new ListboxGroupElement
                {
                    Text = city.Name, Xoffset = 138, VerticalAlignment = VerticalAlignment.Center,
                    FrontColorOverride = city.CivilDisorder ? DisorderTextColour : null
                },
            ];

            // The citizens like in the city window (the specialists can't be changed here)
            var icons = CitizenIcons.For(city, Game, out _);
            var iconWidth = Images.GetImageWidth(Active.PicSources["people"][0], Active);
            var spacing = city.Size > 1
                ? Math.Min(MaxIconSpacing, (CitizensWidth - iconWidth) / (float)(city.Size - 1))
                : MaxIconSpacing;
            for (var j = 0; j < icons.Length; j++)
            {
                lists.Add(new ListboxGroupElement
                {
                    Icon = Active.PicSources["people"][icons[j] + CitizenIcons.IconsPerEpoch * Civ.Epoch],
                    Xoffset = 248 + (int)(j * spacing)
                });
            }

            groups.Add(new ListboxGroup()
            {
                Elements = lists,
                Height = 32
            });
        }

        var listbox = new Listbox(this)
        {
            Width = 595,
            Height = 305,
            Location = new(LayoutPadding.Left + 2, LayoutPadding.Top + 80),
            Rows = 9,
            Selectable = false,
            Looks = new ListboxLooks()
            {
                FontSize = 16,
                TextColorFront = new Color(223, 223, 223, 255),
                TextColorShadow = new Color(67, 67, 67, 255)
            },
            Groups = groups
        };
        listbox.ItemSelected += (_, i) => GameScreen.ShowDialog(new CityWindow(GameScreen, Civ.Cities[i.Index]));
        Controls.Add(listbox);

        AddButton(Labels.For(LabelIndex.OK));
    }
}
