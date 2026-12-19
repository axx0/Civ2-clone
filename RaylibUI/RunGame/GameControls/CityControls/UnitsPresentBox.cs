using Civ2engine;
using Civ2engine.Enums;
using Civ2engine.Events;
using Civ2engine.IO;
using RaylibUI.RunGame.Commands.Orders;
using Model.Controls;
using Model.Core.Cities;
using RaylibUI.BasicTypes;
using System;
using System.Linq;
using System.Drawing;
using System.Text.RegularExpressions;

namespace RaylibUI.RunGame.GameControls.CityControls;

public class UnitsPresentBox : Listbox
{
    private readonly CityWindow _cityWindow;
    private readonly CityInfoArea _infoArea;
    private float _oldScale = 0f;

    public UnitsPresentBox(CityWindow cityWindow, CityInfoArea infoArea) : base(cityWindow)
    {
        _cityWindow = cityWindow;
        _infoArea = infoArea;

        HorizontalStacking = true;
        Selectable = false;

        ItemSelected += OpenPopup;
    }

    public override void OnResize()
    {
        var active = _cityWindow.MainWindow.ActiveInterface;
        var properties = _cityWindow.CityWindowProps.InfoPanel.UnitsPresent;

        Rows = properties.Rows;
        Columns = properties.Columns;
        Looks = new()
        {
            Font = active.Look.CityWindowFont,
            FontSize = _cityWindow.ScaledFontSize,
            TextColorFront = Raylib_CSharp.Colors.Color.Black,
            TextColorShadow = new Raylib_CSharp.Colors.Color(135, 135, 135, 255)
        };

        if (_oldScale != _cityWindow.Scale)
        {
            Groups = MakeEntries(_cityWindow);
            _oldScale = _cityWindow.Scale;
        }

        _cityWindow.Place(this, properties.Box);     // inside the info area, so relative to it

        // All units fit in one row: half the height, centred vertically in the box
        if (Groups.Count <= Columns)
        {
            Height /= 2;
            Location = new(Location.X, Location.Y + Height / 2);
        }

        Visible = _infoArea.Mode == CityDisplayMode.Info;

        base.OnResize();
    }

    static List<ListboxGroup> MakeEntries(CityWindow cityWindow)
    {
        var units = cityWindow.City.UnitsInCity;
        var properties = cityWindow.CityWindowProps.InfoPanel.UnitsPresent;

        List<ListboxGroup> groups = [];
        foreach (var unit in units)
        {
            var group = new ListboxGroup()
            {
                Elements = [
                    new ListboxGroupElement { Unit = unit, Game = cityWindow.CurrentGameScreen.Game,
                        ScaleIcon = ImageUtils.ZoomScale(-2 + (int)(6 * (cityWindow.Scale - 1)))},    // zoom = -5 / -2 / 1
                    new ListboxGroupElement { Text = ShortCityName(cityWindow.City), Xoffset = 0, 
                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom }],
                // Rounded down, so all the rows fit in the box's height
                Height = (int)(properties.Box.Height / properties.Rows * cityWindow.Scale)
            };
            groups.Add(group);
        }
        return groups;
    }

    private void OpenPopup(object? sender, ListboxSelectionEventArgs args)
    {
        var city = _cityWindow.City;
        var screen = _cityWindow.CurrentGameScreen;
        var unit = city.UnitsInCity[args.Index];

        // Only our own units can be given orders
        if (unit.Owner != screen.Player.Civilization) return;

        var title = $"{unit.Owner.Adjective}{(unit.Veteran ? " Veteran" : "")} {unit.Name}";
        screen.ShowPopup("UNITOPTIONS",
            handleButtonClick: (_, i, _, _) =>
            {
                switch (i)
                {
                    case 1: // Sleep / Board next ship
                        unit.Order = (int)OrderType.Sleep;
                        break;
                    case 2:
                        unit.Order = (int)OrderType.Fortify;
                        break;
                    case 3:
                        var wasActive = screen.Player.ActiveUnit == unit;
                        DisbandOrder.DisbandUnit(screen.Game, unit);
                        if (wasActive)
                        {
                            screen.Game.ChooseNextUnit();
                        }
                        break;
                    case 4:
                    case 5:
                        // The order goes at once (the panel is refreshed below); the unit becomes active once the city window is closed
                        unit.Order = (int)OrderType.NoOrders;
                        screen.AddDialogClosedAction(_cityWindow, () =>
                        {
                            screen.ActivateUnit(unit);
                            screen.TriggerMapEvent(new MapEventArgs(MapEventType.CenterOnTile) { CenterTile = unit.CurrentLocation });
                        });
                        if (i == 5)
                        {
                            screen.CloseDialog(_cityWindow);
                        }
                        break;
                }

                RefreshInfoArea();
            },
            replaceStrings: [title, "", $"{unit.HomeCity?.Name ?? "NONE"}"],
            options:
            [
                Labels.For(LabelIndex.Nochanges), Labels.For(LabelIndex.SleepBoardnextship),
                Labels.For(LabelIndex.Fortify), Labels.For(LabelIndex.Disband),
                Labels.For(LabelIndex.ActivateUnit), Labels.For(LabelIndex.ActivateUnitandCloseCityScreen)
            ],
            selectedOption: 0,
            dialogImage: [new DialogUnit(unit) { Scale = 2f, Stacked = false }]);
    }

    public void RefreshInfoArea()
    {
        _oldScale = 0f;
        _infoArea.OnResize();
        _cityWindow.Controls.OfType<UnitSupportBox>().FirstOrDefault()?.Refresh();
    }


    /// <summary>
    /// Returns 3 character city name
    /// </summary>
    /// <param name="city"></param>
    /// <returns></returns>
    private static string ShortCityName(City city)
    {
        return city == null ? "NON" : city.Name.Length < 3 ? city.Name : city.Name[..3];
    }
}