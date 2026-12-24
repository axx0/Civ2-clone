using Civ2engine;
using Civ2engine.IO;
using Model.Controls;
using RaylibUI.BasicTypes;
using RaylibUI.BasicTypes.Controls;
using RaylibUtils;

namespace RaylibUI.RunGame.GameControls.CityControls;

public class ImprovementsBox : Listbox
{
    private readonly CityWindow _cityWindow;
    private float _oldScale = 0f;

    public ImprovementsBox(CityWindow cityWindow) : base(cityWindow)
    {
        _cityWindow = cityWindow;

        Selectable = false;

        ItemSelected += SellSelectedImprovement;
    }

    public override void OnResize()
    {
        var active = _cityWindow.MainWindow.ActiveInterface;
        var properties = _cityWindow.CityWindowProps.Improvements;

        Rows = properties.Rows;
        Looks = new ListboxLooks()
        {
            Font = active.Look.CityWindowFont,
            FontSize = _cityWindow.ScaledFontSize,
            TextColorFront = properties.LabelColor,
            TextColorShadow = properties.LabelColorShadow,
            TextShadowOffset = properties.ShadowOffset
        };

        if (_oldScale != _cityWindow.Scale)
        {
            Groups = MakeEntries(_cityWindow);
            _oldScale = _cityWindow.Scale;
        }

        _cityWindow.Place(this, properties.Box);
        Width += ScrollBar.ScrollbarDimDefault;     // the box is the list area; the scrollbar comes on top of it

        base.OnResize();
    }

    /// <summary>Rebuilds the list after the city's improvements changed.</summary>
    public void Refresh()
    {
        Groups = MakeEntries(_cityWindow);
        OnResize();
    }

    static List<ListboxGroup> MakeEntries(CityWindow cityWindow)
    {
        var active = cityWindow.MainWindow.ActiveInterface;
        var improvements = cityWindow.City.Improvements;
        var firstWonderIndex = cityWindow.CurrentGameScreen.Game.Rules.FirstWonderIndex;

        List<ListboxGroup> groups = [];
        foreach (var improvement in improvements)
        {
            var icon = improvement.Icon ?? active.GetImprovementImage(improvement, firstWonderIndex);
            var iconScale = 0.5f * cityWindow.Scale;
            var iconWidth = Images.GetImageWidth(icon, active, iconScale);

            List<ListboxGroupElement> elements =
                [new ListboxGroupElement { Icon = icon, ScaleIcon = iconScale, Xoffset = (int)(3 * cityWindow.Scale) },
                 new ListboxGroupElement { Text = improvement.Name, Xoffset = iconWidth + (int)(8 * cityWindow.Scale) }];
            if (!improvement.IsWonder)   // Wonders can't be sold, so they have no gold icon
            {
                elements.Add(new ListboxGroupElement { Icon = active.PicSources["gold,large"][0],
                                                       ScaleIcon = 12f / 14f * cityWindow.Scale, Xoffset = (int)(149 * cityWindow.Scale) });
            }

            var group = new ListboxGroup()
            {
                Elements = elements,
                Height = (int)(12 * cityWindow.Scale)
            };
            groups.Add(group);
        }
        return groups;
    }

    private void SellSelectedImprovement(object? sender, ListboxSelectionEventArgs args)
    {
        var city = _cityWindow.City;
        var screen = _cityWindow.CurrentGameScreen;
        var active = _cityWindow.MainWindow.ActiveInterface;
        var improvement = city.Improvements[args.Index];

        if (improvement.IsWonder) return;   // Wonders can't be sold

        if (city.ImprovementSold)
        {
            screen.Sounds.Play(SoundEvents.SellRefused);
            screen.ShowPopup("ALREADYSOLD", dialogImage: [new DialogCity(city) { Scale = 2f }]);
        }
        else if (city.Improvements[args.Index].Type == 1)   // Can't sell palace
        {
            screen.Sounds.Play(SoundEvents.SellRefused);
            screen.ShowPopup("CANTHOCKTHIS", dialogImage: [new DialogSourceImage(improvement.Icon ??
                    active.GetImprovementImage(improvement, screen.Game.Rules.FirstWonderIndex)) { Scale = 2f }]);
        }
        else
        {
            screen.ShowPopup("HOCKTHIS",
                handleButtonClick: (button, i, arg3, arg4) =>
                {
                    if (i == 0 && button == Labels.Ok)
                    {
                        if (city.SellImprovement(improvement))
                        {
                            city.Owner.Money += improvement.Cost * 10;
                        }
                        screen.Sounds.Play(SoundEvents.SellImprovement);
                        _cityWindow.UpdateProduction();
                        _cityWindow.RefreshHeader();
                        screen.StatusPanel.Update();
                        Groups = MakeEntries(_cityWindow);
                        OnResize();
                    }
                },
                dialogImage: [new DialogSourceImage(improvement.Icon ??
                    active.GetImprovementImage(improvement, screen.Game.Rules.FirstWonderIndex)) { Scale = 2f }],
                replaceStrings: [improvement.Name],
                replaceNumbers: [improvement.Cost * 10]);
        }
    }
}
