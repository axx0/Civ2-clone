using Civ2engine.Enums;
using Civ2engine.Events;
using Path = Civ2engine.Units.Path;
using Civ2engine.IO;
using Model.Controls;
using RaylibUI.RunGame.Commands.Orders;
using Raylib_CSharp.Colors;
using RaylibUI.BasicTypes;

namespace RaylibUI.RunGame.GameControls.CityControls;

public class UnitSupportBox : Listbox
{
    private readonly CityWindow _cityWindow;
    private readonly CityLabel _label;
    private float _oldScale = 0f;

    /// <param name="label">The "Units supported" label; shown only when the units fit in one row.</param>
    public UnitSupportBox(CityWindow cityWindow, CityLabel label) : base(cityWindow)
    {
        _cityWindow = cityWindow;
        _label = label;

        HorizontalStacking = true;
        Selectable = false;

        ItemSelected += OpenPopup;
    }

    /// <summary>
    /// Rebuild the units shown (otherwise only done when the window's scale changes).
    /// </summary>
    public void Refresh()
    {
        _oldScale = 0f;
        OnResize();
    }

    public override void OnResize()
    {
        var active = _cityWindow.MainWindow.ActiveInterface;
        var properties = _cityWindow.CityWindowProps.UnitSupport;

        Rows = properties.Rows;
        Columns = properties.Columns;
        Looks = new ListboxLooks()
        {
            Font = active.Look.CityWindowFont,
            FontSize = _cityWindow.ScaledFontSize,
            TextColorFront = Color.Black,
            TextColorShadow = Color.Gray
        };

        if (_oldScale != _cityWindow.Scale)
        {
            Groups = MakeEntries(_cityWindow);
            _oldScale = _cityWindow.Scale;
        }

        _cityWindow.Place(this, properties.Box);

        // All units fit in one row: half the height, centred vertically in the box, and the label shows
        _label.Visible = Groups.Count <= Columns;
        if (Groups.Count <= Columns)
        {
            Height = Height / 2;
            Location = new(Location.X, Location.Y + Height / 2);
        }

        base.OnResize();
    }

    static List<ListboxGroup> MakeEntries(CityWindow cityWindow)
    {
        var units = cityWindow.City.SupportedUnits;
        var properties = cityWindow.CityWindowProps.UnitSupport;

        List<ListboxGroup> groups = [];
        foreach (var unit in units)
        {
            var group = new ListboxGroup()
            {
                Elements = [new ListboxGroupElement { Unit = unit, Game = cityWindow.CurrentGameScreen.Game, ScaleIcon = ImageUtils.ZoomScale(-3 + (int)(6 * (cityWindow.Scale - 1)))}],    // zoom = -6 / -3 / 0
                // Rounded down, so all the rows fit in the box's height
                Height = (int)(properties.Box.Height / properties.Rows * cityWindow.Scale)
            };
            groups.Add(group);
        }

        return groups;
    }

    // Number of options CHILDCLICK has in game.txt (no changes, centre, centre and close, return home)
    private const int GameTextOptionCount = 4;

    private void OpenPopup(object? sender, ListboxSelectionEventArgs args)
    {
        var city = _cityWindow.City;
        var screen = _cityWindow.CurrentGameScreen;
        var unit = city.SupportedUnits[args.Index];

        // Only our own units can be disbanded
        var ownUnit = unit.Owner == screen.Player.Civilization;

        screen.ShowPopup("CHILDCLICK",
            handleButtonClick: (_, i, _, _) =>
            {
                if (i == 2)
                {
                    // Center map on unit and close city screen
                    screen.AddDialogClosedAction(_cityWindow, () =>
                    {
                        var tile = unit.CurrentLocation;
                        if (unit.Dead || tile == null) return;

                        if (ownUnit && unit.AwaitingOrders)
                        {
                            screen.ActivateUnit(unit);
                        }
                        else
                        {
                            // No moves left or it has orders (fortified, asleep, ...): just look at the unit's tile
                            screen.Game.ActivePlayer.ActiveTile = tile;
                            screen.ActiveMode = screen.ViewPiece;
                        }

                        screen.TriggerMapEvent(new MapEventArgs(MapEventType.CenterOnTile) { CenterTile = tile });
                    });
                    screen.CloseDialog(_cityWindow);
                    return;
                }

                bool wasActive;
                if (i == 3)
                {
                    // Order unit to return home
                    var home = unit.HomeCity;
                    if (!ownUnit || home == null || unit.CurrentLocation == home.Location) return;

                    var path = Path.CalculatePathBetween(screen.Game, unit.CurrentLocation, home.Location, unit.Domain,
                        unit.MaxMovePoints, unit.Owner, unit.Alpine, unit.IgnoreZonesOfControl);
                    if (path == null) return;

                    wasActive = screen.Player.ActiveUnit == unit;
                    unit.Order = (int)OrderType.GoTo;
                    unit.GoToX = home.Location.X;
                    unit.GoToY = home.Location.Y;
                    path.Follow(screen.Game, unit);
                    if (wasActive && unit.MovePoints <= 0)
                    {
                        screen.Game.ChooseNextUnit();
                    }

                    _cityWindow.Controls.OfType<CityInfoArea>().FirstOrDefault()
                        ?.Controls.OfType<UnitsPresentBox>().FirstOrDefault()?.RefreshInfoArea();
                    Refresh();
                    return;
                }

                // The options from game.txt come first, ours is added after them
                if (i != GameTextOptionCount || !ownUnit) return;

                wasActive = screen.Player.ActiveUnit == unit;
                DisbandOrder.DisbandUnit(screen.Game, unit);
                if (wasActive)
                {
                    screen.Game.ChooseNextUnit();
                }

                // Rebuild the units shown in both panels
                _cityWindow.Controls.OfType<CityInfoArea>().FirstOrDefault()
                    ?.Controls.OfType<UnitsPresentBox>().FirstOrDefault()?.RefreshInfoArea();
                Refresh();
            },
            extraOptions: ownUnit ? [Labels.For(Civ2engine.LabelIndex.DisbandUnit)] : null,
            replaceStrings: [$"{unit.Owner.Adjective} {unit.Name}", $"({unit.CurrentLocation.X},{unit.CurrentLocation.Y})"],
            dialogImage: [new DialogUnit(unit) { Scale = 2f, Stacked = false }]);
    }
}