using JetBrains.Annotations;
using Civ2engine.IO;
using Model.Controls;
using Model.Input;
using Civ2engine;

namespace RaylibUI.RunGame.Commands.Cheat;

/// <summary>
/// Turns the Cheat menu on and off. The first time a game goes into cheat mode it must be confirmed,
/// and that can't be undone: only the menu can be turned off again afterwards.
/// </summary>
[UsedImplicitly]
public class ToggleCheatMode(GameScreen gameScreen)
    : AlwaysOnCommand(gameScreen, CommandIds.CheatToggleMode, [new Shortcut(Key.K, ctrl: true)])
{
    public override void Action()
    {
        var options = GameScreen.Game.Options;
        if (options.CheatMode)
        {
            options.CheatMenu = !options.CheatMenu;
            return;
        }

        // Buttons are in game.txt order (No, Yes). No is selected by default
        GameScreen.ShowPopup("REALLYCHEAT",
            handleButtonClick: (_, index, _, _) =>
            {
                if (index == 1)
                {
                    options.CheatMode = true;
                    options.CheatMenu = true;
                }
            },
            options: [Labels.For(LabelIndex.No), Labels.For(LabelIndex.Yes)],
            selectedOption: 0,
            dialogImage: [new DialogPicture("backgroundImageSmall2")]);
    }
}
