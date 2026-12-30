using Civ2engine;
using Civ2engine.IO;
using JetBrains.Annotations;
using Model.Controls;
using Model.Input;

namespace RaylibUI.RunGame.Commands;

/// <summary>
/// Kingdom / Revolution: asks whether to overthrow the government, and when the answer is yes the revolution begins (Anarchy
/// until the next Oedo year). The command is disabled during Anarchy (and when the scenario forbids changing the government).
/// </summary>
[UsedImplicitly]
public class Revolution(GameScreen gameScreen)
    : AlwaysOnCommand(gameScreen, CommandIds.Revolution, [new Shortcut(Key.R, shift: true)])
{
    protected override bool IsEnabled()
    {
        var civ = GameScreen.Game.GetPlayerCiv;
        return base.IsEnabled() && civ != null && GameScreen.Game.CanStartRevolution(civ);
    }

    public override void Action()
    {
        var civ = GameScreen.Game.GetPlayerCiv;
        var government = GameScreen.Game.Rules.Governments[civ.Government];

        // ReSharper disable once StringLiteralTypo
        GameScreen.ShowPopup("REVOLUTION", DialogClick, replaceStrings: [civ.Adjective, government.Name], showCancel: false,
            dialogImage: GameScreen.GovernmentIcon(civ.Government, 2f));
    }

    private void DialogClick(string button, int option, IList<bool>? _, IDictionary<string, string>? _2)
    {
        // The options are Yes and No
        if (button == Labels.Ok && option == 0)
        {
            GameScreen.ShowStartRevolution(GameScreen.Game.GetPlayerCiv);
        }
    }
}
