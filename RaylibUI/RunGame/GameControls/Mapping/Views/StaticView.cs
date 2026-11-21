using Civ2engine.MapObjects;
using Model.Core.Mapping;
using RaylibUI.RunGame.GameControls.Mapping.Views.ViewElements;

namespace RaylibUI.RunGame.GameControls.Mapping.Views;

public class StaticView : BaseGameView
{
    /// <param name="location">Tile to keep in view (default: the player's active tile)</param>
    public StaticView(GameScreen gameScreen, IGameView? currentView, int viewHeight,
        int viewWidth, bool forceRedraw, Tile? location = null) : base(gameScreen, location ?? gameScreen.Player.ActiveTile,
        currentView, viewHeight, viewWidth, true, 2000, Array.Empty<Tile>(), forceRedraw)
    {
        SetAnimation([]);
    }
}