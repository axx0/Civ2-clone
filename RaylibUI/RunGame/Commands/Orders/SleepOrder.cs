using JetBrains.Annotations;
using Model;
using Model.Controls;
using Model.Input;

namespace RaylibUI.RunGame.Commands.Orders;
 
[UsedImplicitly]
public class SleepOrder(GameScreen gameScreen) : Order(gameScreen, new Shortcut(Key.S), CommandIds.SleepOrder)
{
    public override bool Update()
    {
        var unit = GameScreen.Player.ActiveUnit;
        if (unit == null)
        {
            return SetCommandState(CommandStatus.Invalid);
        }

        // A trireme can't sentry, it would sit at sea (the can't-do dialog is shown)
        return SetCommandState(unit.ShipMustStayNearLand ? CommandStatus.Disabled : CommandStatus.Normal);
    }

    public override void Action()
    {
        var game = GameScreen.Game;
        GameScreen.Player.ActiveUnit?.Sleep();
        game.ChooseNextUnit();
    }
}