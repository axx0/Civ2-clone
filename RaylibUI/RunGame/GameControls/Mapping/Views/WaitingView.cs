using Civ2engine.MapObjects;
using Civ2engine.Units;
using Model.Core.Mapping;
using RaylibUI.RunGame.GameControls.Mapping.Views.ViewElements;

namespace RaylibUI.RunGame.GameControls.Mapping.Views;

public class WaitingView : BaseGameView
{
    public WaitingView(GameScreen gameScreen, IGameView? currentView, int viewHeight,
        int viewWidth, bool forceRedraw, Tile centre) : base(gameScreen, centre,
        currentView, viewHeight, viewWidth, true, 200, Array.Empty<Tile>(), forceRedraw)
    {
        var activeInterface = gameScreen.Main.ActiveInterface;

        var activeTile = gameScreen.Player.ActiveTile;
        SetAnimation(new[]
        {
            new TextureElement(texture: TextureCache.GetImage(activeInterface.MapImages.ViewPiece),
                location: GetPosForTile(activeTile), activeTile)
        });


        SetAnimation(Array.Empty<TextureElement>());
    }
}