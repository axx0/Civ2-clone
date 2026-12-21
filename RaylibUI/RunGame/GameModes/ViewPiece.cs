using Model.Input;
using System.Numerics;
using Civ2engine;
using Civ2engine.IO;
using Civ2engine.MapObjects;
using Civ2engine.Terrains;
using Model.Controls;
using Model.Core.Mapping;
using Raylib_CSharp.Interact;
using Raylib_CSharp.Transformations;
using RaylibUI.BasicTypes.Controls;
using RaylibUI.RunGame.GameControls;
using RaylibUI.RunGame.GameControls.Mapping.Views;

namespace RaylibUI.RunGame.GameModes;

public class ViewPiece : IGameMode
{
    private readonly GameScreen _gameScreen;
    private readonly LabelControl _title;

    public ViewPiece(GameScreen gameScreen)
    {
        _gameScreen = gameScreen;
        var look = gameScreen.MainWindow.ActiveInterface.Look;

        _title = new LabelControl(gameScreen, Labels.For(LabelIndex.ViewingPieces), true,
            horizontalAlignment: HorizontalAlignment.Center, font: look.StatusPanelLabelFont, fontSize: 18, spacing: 0,
            colorFront: look.MovingUnitsViewingPiecesLabelColor,
            colorShadow: look.MovingUnitsViewingPiecesLabelColorShadow, shadowOffset: new Vector2(1, 0));

        Actions = new Dictionary<Key, Func<bool>>
        {
            {
                Key.Enter, () =>
                {
                    if (_gameScreen.Player.IsWaitingAtEndOfTurn) return false;

                    var playerActiveTile = _gameScreen.Game.ActivePlayer.ActiveTile;
                    if (playerActiveTile.CityHere != null)
                    {
                        _gameScreen.ShowCityWindow(playerActiveTile.CityHere);
                        return true;
                    }

                    if (playerActiveTile.UnitsHere.Any(u => u.MovePoints > 0))
                    {
                        _gameScreen.ActivateUnits(playerActiveTile);
                        return true;
                    }

                    /*else if (_gameScreen.StatusPanel.WaitingAtEndOfTurn)
                    {
                        main.StatusPanel.End_WaitAtEndOfTurn();
                    }*/
                    return false;
                }
            },
            {
                Key.Space, () =>
                {
                    var city = _gameScreen.Game.ActivePlayer.ActiveTile.CityHere;
                    if (city == null) return false;
                    _gameScreen.ShowCityWindow(city);
                    return true;
                }
            },

            { Key.D7, () => SetActive(-1, -1) }, { Key.D8, () => SetActive(0, -2) },
            { Key.D9, () => SetActive(1, -1) },
            { Key.D1, () => SetActive(-1, 1) }, { Key.D2, () => SetActive(0, 2) },
            { Key.D3, () => SetActive(1, 1) },
            { Key.D4, () => SetActive(-2, 0) }, { Key.D6, () => SetActive(2, 0) },

            { Key.Up, () => SetActive(0, -2) }, { Key.Down, () => SetActive(0, 2) },
            { Key.Left, () => SetActive(-2, 0) }, { Key.Right, () => SetActive(2, 0) },
        };
    }

    private Dictionary<Key,Func<bool>> Actions { get; }

    private bool SetActive(int deltaX, int deltaY)
    {
        var activeTile = _gameScreen.Game.ActivePlayer.ActiveTile;
        var newX = activeTile.X + deltaX;
        var newY = activeTile.Y + deltaY;
        if (activeTile.Map.IsValidTileC2(newX, newY))
        {
            _gameScreen.Game.ActivePlayer.ActiveTile = activeTile.Map.TileC2(newX, newY);
            return true;
        }
        if (!activeTile.Map.Flat && newY >= -1 && newY < activeTile.Map.YDim)
        {
            if (newX < 0)
            {
                newX += activeTile.Map.XDimMax;
            }
            else
            {
                newX -= activeTile.Map.XDimMax;
            }

            if (activeTile.Map.IsValidTileC2(newX, newY))
            {
                _gameScreen.Game.ActivePlayer.ActiveTile = activeTile.Map.TileC2(newX, newY);
                return true;
            }
        }

        return false;
    }

    public IGameView GetDefaultView(GameScreen gameScreen, IGameView? currentView, int viewHeight, int viewWidth,
        bool forceRedraw, Tile centre)
    {
        if (!forceRedraw && currentView is WaitingView animation)
        {
            if (animation.ViewWidth == viewWidth && animation.ViewHeight == viewHeight &&
                animation.Location == centre)

            {
                // Played again from the start (the map restarts its clock on every view switch)
                return animation;
            }
        }
        _gameScreen.StatusPanel.Update();
        return new WaitingView(gameScreen, currentView, viewHeight, viewWidth, forceRedraw, centre);
    }

    public bool MapClicked(Tile tile, MouseButton mouseButton)
    {
        if (mouseButton == MouseButton.Left)
        {
            if (tile.CityHere != null)
            {
                _gameScreen.ShowCityWindow(tile.CityHere);
            }
            else
            {
                return _gameScreen.ActivateUnits(tile);
            }
        }

        _gameScreen.Game.ActivePlayer.ActiveTile = tile;
        return true;
    }

    public bool HandleKeyPress(Shortcut key)
    {
        return Actions.TryGetValue(key.Key, out var action) && action();
    }

    public bool Activate()
    {
        return true;
    }

    public void PanelClick()
    {
        if (_gameScreen.Player.ActiveUnit is {Dead: false} unit)
        {
            // Back to the unit: the view piece goes and the unit blinks again. The map only moves if the
            // unit isn't in the current view (the unit view keeps the view when the unit is visible).
            _gameScreen.Player.ActiveTile = unit.CurrentLocation;
            _gameScreen.ClearMapCentre();
            _gameScreen.ActiveMode = _gameScreen.Moving;
        }
        else
        {
            _gameScreen.Game.ChooseNextUnit();
        }
    }

    public IList<IControl> GetSidePanelContents(Rectangle bounds)
    {
        var controls = new List<IControl> { _title };

        var fontSize = _gameScreen.ToTPanelLayout ? 14 : 18;
        _title.FontSize = fontSize;
        var unitZoom = _gameScreen.ToTPanelLayout ? -1 : 1;
        var labelHeight = _title.TextSize.Y;

        _title.Location = new(bounds.X, bounds.Y);
        _title.Width = (int)bounds.Width;
        _title.Height = (int)labelHeight;

        var currentX = bounds.X;
        var currentY = bounds.Y + _title.Height;

        // Draw location & tile type on the active square
        var activeTile = _gameScreen.Player.ActiveTile;
        var label1 = new StatusLabel(_gameScreen, $"{Labels.For(LabelIndex.Loc)}: ({activeTile.X}, {activeTile.Y}) {activeTile.Island}", fontSize: fontSize);
        label1.Location = new(currentX, currentY);
        label1.Width = (int)label1.TextSize.X;
        label1.Height = (int)labelHeight;
        controls.Add(label1);
        currentY += labelHeight;

        // Only what the civ knows about the tile is shown, unless the map is revealed
        var known = KnownTile.For(activeTile, _gameScreen.VisibleCivId);

        // Tile name (nothing for a tile that has never been seen)
        float tileLabelWidth = 0;
        if (known.TerrainName != null)
        {
            var terrainName = known.TerrainName;
            if (known.River)
            {
                terrainName = string.Join(", ", terrainName, Labels.For(LabelIndex.River));
            }
            var tileLabel = new StatusLabel(_gameScreen, $"({terrainName})", fontSize: fontSize);
            tileLabelWidth = tileLabel.TextSize.X;
            tileLabel.Location = new(currentX, currentY);
            tileLabel.Width = (int)tileLabel.TextSize.X;
            tileLabel.Height = (int)labelHeight;
            controls.Add(tileLabel);
            currentY += labelHeight;
        }

        // Specials on tile?
        float specialsLabelWidth = 0;
        if (known.SpecialsName is not null)
        {
            var specialsLabel = new StatusLabel(_gameScreen, $"({known.SpecialsName})", fontSize: fontSize);
            specialsLabel.Location = new(currentX, currentY);
            specialsLabel.Width = (int)specialsLabel.TextSize.X;
            specialsLabel.Height = (int)labelHeight;
            controls.Add(specialsLabel);
            currentY += labelHeight;
        }

        // If road/railroad/irrigation/farmland/mine present
        var improvements = known.Improvements.Select(c => new
        { Imp = _gameScreen.Game.TerrainImprovements[c.Improvement], Const = c }).ToList();
        var improvementText = string.Join(", ",
            improvements.Where(i => i.Imp.ExclusiveGroup != ImprovementTypes.DefenceGroup && !i.Imp.Negative)
                .Select(i => i.Imp.Levels[i.Const.Level].Name));
        float improvLabelWidth = 0;
        if (!string.IsNullOrWhiteSpace(improvementText) && !known.HasCity)
        {
            var improvLabel = new StatusLabel(_gameScreen, $"({improvementText})", fontSize: fontSize);
            improvLabel.Location = new(currentX, currentY);
            improvLabel.Width = (int)improvLabel.TextSize.X;
            improvLabel.Height = (int)labelHeight;
            controls.Add(improvLabel);
            currentY += labelHeight;
        }

        // If airbase/fortress present
        float airbaseLabelWidth = 0;
        if (improvements.Any(i => i.Imp.ExclusiveGroup == ImprovementTypes.DefenceGroup))
        {
            var airbaseText = string.Join(", ",
                improvements.Where(i => i.Imp.ExclusiveGroup == ImprovementTypes.DefenceGroup)
                    .Select(i => i.Imp.Levels[i.Const.Level].Name));
            var airbaseLabel = new StatusLabel(_gameScreen, $"({airbaseText})", fontSize: fontSize);
            airbaseLabel.Location = new(currentX, currentY);
            airbaseLabel.Width = (int)airbaseLabel.TextSize.X;
            airbaseLabel.Height = (int)labelHeight;
            controls.Add(airbaseLabel);
            currentY += labelHeight;
        }

        // If pollution present
        var pollutionText = string.Join(", ",
            improvements.Where(i => i.Imp.Negative)
                .Select(i => i.Imp.Levels[i.Const.Level].Name));
        float pollutionLabelWidth = 0;
        if (!string.IsNullOrWhiteSpace(pollutionText))
        {
            var pollutionLabel = new StatusLabel(_gameScreen, $"({pollutionText})", fontSize: fontSize);
            pollutionLabel.Location = new(currentX, currentY);
            pollutionLabel.Width = (int)pollutionLabel.TextSize.X;
            pollutionLabel.Height = (int)labelHeight;
            controls.Add(pollutionLabel);
            currentY += labelHeight;
            currentY += labelHeight;
        }

        if (_gameScreen.ToTPanelLayout)
        {
            var maximum = new[] { label1.Width, tileLabelWidth, specialsLabelWidth,
                improvLabelWidth, airbaseLabelWidth, pollutionLabelWidth }.Max();
            currentX += maximum;
            currentY = bounds.Y + labelHeight;
        }
        else
        {
            currentX = bounds.X;
        }

        // Units on tile
        var canSeeUnits = CanSeeUnitsOn(activeTile);
        var unitsOnTile = activeTile.UnitsHere.Where(_ => canSeeUnits).ToList();
        for (int i = 0; i < unitsOnTile.Count; i++)
        {
            var unit = unitsOnTile[i];

            var cityNameLabel = new StatusLabel(_gameScreen, (unit.HomeCity == null) ? Labels.For(LabelIndex.NONE) :
                unit.HomeCity.Name, fontSize: fontSize);
            cityNameLabel.Width = (int)cityNameLabel.TextSize.X;
            cityNameLabel.Height = (int)labelHeight;

            var orderLabel = new StatusLabel(_gameScreen, _gameScreen.Game.Order2String(unit.Order), fontSize: fontSize);
            orderLabel.Width = (int)orderLabel.TextSize.X;
            orderLabel.Height = (int)labelHeight;

            var nameLabel = new StatusLabel(_gameScreen, unit.Veteran ? $"{unit.Name} ({Labels.For(LabelIndex.Veteran)})" :
                unit.Name, fontSize: fontSize);
            nameLabel.Width = (int)nameLabel.TextSize.X;
            nameLabel.Height = (int)labelHeight;

            var unitDisplay = new UnitDisplay(_gameScreen, unit, _gameScreen.Game, new Vector2(currentX, currentY),
                _gameScreen.Main.ActiveInterface, ImageUtils.ZoomScale(unitZoom));

            var moveText = unitsOnTile.Count - i == 1 ? Labels.For(LabelIndex.Unit) : Labels.For(LabelIndex.Units);
            var unitsLeftLabel = new StatusLabel(_gameScreen, $"({unitsOnTile.Count - i} {Labels.For(LabelIndex.More)} {moveText})", fontSize: fontSize);
            unitsLeftLabel.Width = (int)unitsLeftLabel.TextSize.X;
            unitsLeftLabel.Height = (int)labelHeight;

            if (_gameScreen.ToTPanelLayout)
            {
                var maximum = new[] { currentX + unitDisplay.Width + cityNameLabel.Width,
                               currentX + unitDisplay.Width + orderLabel.Width,
                               currentX + unitDisplay.Width + nameLabel.Width }.Max();

                // max for next unit
                float maximumNu = 0;
                if (i < unitsOnTile.Count - 1)
                {
                    var nextUnit = unitsOnTile[i + 1];
                    var cityNameLabelNu = new StatusLabel(_gameScreen, (nextUnit.HomeCity == null) ? Labels.For(LabelIndex.NONE) :
                                    nextUnit.HomeCity.Name, fontSize: fontSize);
                    var cityNameLabelWidthNu = cityNameLabelNu.TextSize.X;
                    var orderLabelNu = new StatusLabel(_gameScreen, _gameScreen.Game.Order2String(nextUnit.Order), fontSize: fontSize);
                    var orderLabelWidthNu = orderLabelNu.TextSize.X;
                    var nameLabelNu = new StatusLabel(_gameScreen, nextUnit.Veteran ? $"{nextUnit.Name} ({Labels.For(LabelIndex.Veteran)})" :
                            nextUnit.Name, fontSize: fontSize);
                    var nameLabelWidthNu = nameLabelNu.TextSize.X;

                    maximumNu = new[] { maximum + unitDisplay.Width + cityNameLabelWidthNu,
                               maximum + unitDisplay.Width + orderLabelWidthNu,
                               maximum + unitDisplay.Width + nameLabelWidthNu }.Max();
                }

                // Draw unit
                if (i == unitsOnTile.Count - 1 &&
                    maximum < bounds.X + bounds.Width ||
                    i < unitsOnTile.Count - 1 &&
                    (maximumNu < bounds.X + bounds.Width ||
                    maximumNu >= bounds.X + bounds.Width &&
                    maximum + unitsLeftLabel.Width < bounds.X + bounds.Width))
                {
                    unitDisplay.Location = new Vector2(unitDisplay.Location.X, unitDisplay.Location.Y);
                    controls.Add(unitDisplay);
                    cityNameLabel.Location = new(currentX + unitDisplay.Width, currentY);
                    orderLabel.Location = new(currentX + unitDisplay.Width, currentY + labelHeight);
                    nameLabel.Location = new(currentX + unitDisplay.Width, currentY + 2 * labelHeight);
                    controls.Add(cityNameLabel);
                    controls.Add(orderLabel);
                    controls.Add(nameLabel);

                    currentX = maximum;
                }
                // Units left text
                else if (i == unitsOnTile.Count - 1 &&
                    currentX + unitsLeftLabel.Width < bounds.X + bounds.Width ||
                    i < unitsOnTile.Count - 1 &&
                    maximumNu >= bounds.X + bounds.Width &&
                    currentX + unitsLeftLabel.Width < bounds.X + bounds.Width)
                {
                    unitsLeftLabel.Location = new(currentX, currentY);
                    controls.Add(unitsLeftLabel);
                    break;
                }
            }
            else
            {
                // Draw unit
                if (i == unitsOnTile.Count - 1 &&
                    currentY + 3 * labelHeight < bounds.Y + bounds.Height ||
                    i < unitsOnTile.Count - 1 &&
                    (currentY + 6 * labelHeight < bounds.Y + bounds.Height ||
                    currentY + 6 * labelHeight >= bounds.Y + bounds.Height &&
                    currentY + 4 * labelHeight < bounds.Y + bounds.Height))
                {
                    unitDisplay.Location = new Vector2(unitDisplay.Location.X, unitDisplay.Location.Y + (3 * labelHeight - unitDisplay.Height) / 2);
                    controls.Add(unitDisplay);
                    cityNameLabel.Location = new(currentX + unitDisplay.Width, currentY);
                    orderLabel.Location = new(currentX + unitDisplay.Width, currentY + labelHeight);
                    nameLabel.Location = new(currentX + unitDisplay.Width, currentY + 2 * labelHeight);
                    controls.Add(cityNameLabel);
                    controls.Add(orderLabel);
                    controls.Add(nameLabel);

                    currentY += 3 * labelHeight;
                }
                // Units left text
                else if (i == unitsOnTile.Count - 1 &&
                    currentY + labelHeight < bounds.Y + bounds.Height ||
                    i < unitsOnTile.Count - 1 &&
                    currentY + 6 * labelHeight >= bounds.Y + bounds.Height &&
                    currentY + labelHeight < bounds.Y + bounds.Height)
                {
                    unitsLeftLabel.Location = new(currentX, currentY);
                    controls.Add(unitsLeftLabel);
                    break;
                }
            }
        }

        // End of Turn message
        var endOfTurnColors = _gameScreen.Main.ActiveInterface.Look.EndOfTurnColors;
        if (_gameScreen.Player.IsWaitingAtEndOfTurn && endOfTurnColors is { Length: > 0 })
        {
            const double blinkInterval = 0.5;   // seconds
            var endOfTurnLabel = new BlinkingStatusLabel(_gameScreen, Labels.For(LabelIndex.EndOfTurn), endOfTurnColors, blinkInterval, fontSize);
            endOfTurnLabel.Location = new(bounds.X, bounds.Y + bounds.Height - 2 * labelHeight);
            endOfTurnLabel.Width = (int)endOfTurnLabel.TextSize.X + 1;
            endOfTurnLabel.Height = (int)labelHeight;
            controls.Add(endOfTurnLabel);

            var pressEnterLabel = new BlinkingStatusLabel(_gameScreen, $"({Labels.For(LabelIndex.PressEnter)})", endOfTurnColors, blinkInterval, fontSize);
            pressEnterLabel.Location = new(bounds.X + 5, bounds.Y + bounds.Height - labelHeight);
            pressEnterLabel.Width = (int)pressEnterLabel.TextSize.X + 1;
            pressEnterLabel.Height = (int)labelHeight;
            controls.Add(pressEnterLabel);
        }

        controls.ForEach(c => c.OnResize());
        return controls;
    }

    /// <summary>
    /// Units on a tile are only listed where the viewer can see them: everywhere when the map is revealed,
    /// in a city only if it is the viewer's own, and elsewhere only on tiles that are currently in sight.
    /// </summary>
    private bool CanSeeUnitsOn(Tile tile)
    {
        if (tile.Map.MapRevealed) return true;

        var viewer = _gameScreen.VisibleCivId;
        if (tile.CityHere != null) return tile.CityHere.OwnerId == viewer;

        return tile.Map.IsCurrentlyVisible(tile, viewer);
    }

    public void MouseDown(Tile tile)
    {
        // NO op
    }

    public void MouseClear()
    {
        
    }
}
