using JetBrains.Annotations;
using Model;
using Model.Controls;
using Civ2engine.UnitActions;
using Model.Input;

namespace RaylibUI.RunGame.Commands.Orders;

[UsedImplicitly]
public class SkipOrder(GameScreen gameScreen) : Order(gameScreen, new Shortcut(Key.Space), CommandIds.SkipOrder)
{
    public override bool Update()
    {
        return SetCommandState(GameScreen.Player.ActiveUnit != null ? CommandStatus.Normal : CommandStatus.Invalid);
    }

    public override void Action()
    {
        var unit = GameScreen.Game.ActivePlayer.ActiveUnit;
        unit?.SkipTurn();
        // Skipping uses up the movement, which ends the unit's turn: a trireme at sea may be lost
        if (unit != null)
        {
            MovementFunctions.CheckTriremeLostAtSea(GameScreen.Game, unit);
        }
        GameScreen.Game.ChooseNextUnit();
    }
}