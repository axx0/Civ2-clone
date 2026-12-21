using Model.Controls;

namespace RaylibUI.RunGame.Commands;

/// <summary>
/// A command of the Cheat menu: only usable while the Cheat menu is turned on.
/// </summary>
public abstract class CheatCommand(GameScreen gameScreen, string commandId, Shortcut[] defaultKeys)
    : AlwaysOnCommand(gameScreen, commandId, defaultKeys)
{
    protected override bool IsEnabled() => base.IsEnabled() && GameScreen.Game.Options.CheatMenu;
}
