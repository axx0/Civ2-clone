using Civ2engine.MapObjects;
using Civ2engine.Units;
using Model.Core.Mapping;
using Model.Core.Units;
using RaylibUI.RunGame.GameControls.Mapping.Views.ViewElements;

namespace RaylibUI.RunGame.GameControls.Mapping.Views;

public class UnitReadyView : BaseGameView
{
    /// <param name="hideUnit">Show the tile without the unit (e.g. a settler that founded a city), no blinking</param>
    /// <param name="centre">Tile the view is centred on (default: the unit's tile)</param>
    public UnitReadyView(GameScreen gameScreen, IGameView? currentView, int viewHeight,
        int viewWidth, Unit unit, bool forceRedraw, bool hideUnit = false, Tile? centre = null) : base(gameScreen,
        centre ?? unit.CurrentLocation, currentView, viewHeight, viewWidth, true, 150, new []{ unit.CurrentLocation },
        forceRedraw)
    {
        this.Unit = unit;
        HideUnit = hideUnit;
        var activeInterface = gameScreen.Main.ActiveInterface;
        var unitTilePos = GetPosForTile(unit.CurrentLocation);
        var unitPos = unitTilePos with
        {
            Y = unitTilePos.Y + Dimensions.TileHeight -
                activeInterface.UnitImages.UnitRectangle.Height.ZoomScale(gameScreen.Zoom)
        };

        if (hideUnit)
        {
            // The tile's other units stay visible (a city on the tile is drawn by the map itself)
            var elements = new List<IViewElement>();
            var tile = unit.CurrentLocation;
            if (tile.CityHere == null && tile.UnitsHere.Any(u => u != unit && !u.Dead))
            {
                ImageUtils.GetUnitTextures(tile.GetTopUnit(u => u != unit && !u.Dead), activeInterface,
                    gameScreen.Game, elements, unitPos);
            }

            SetAnimation(elements);
            return;
        }

        var unitElements = new List<IViewElement>();
        ImageUtils.GetUnitTextures(unit, activeInterface, gameScreen.Game, unitElements, unitPos);

        SetAnimation(unitElements);

        SetAnimation([]);
    }

    public Unit Unit { get; set; }

    /// <summary>
    /// The unit isn't shown (see constructor)
    /// </summary>
    public bool HideUnit { get; }
}
