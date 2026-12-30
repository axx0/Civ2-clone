using System.Diagnostics;
using Model.Input;
using Civ2engine;
using Civ2engine.IO;
using Model.Core;
using Model.Controls;
using Model.Core.GameRules;
using RaylibUI.RunGame.GameControls;

namespace RaylibUI.RunGame.Commands.Cheat;

// Changes the government of a civ at once, like the end of a revolution does (Game.ChangeGovernment). For the player's civ
// the tax rate window is shown, and after it is closed the "$LEADER proclaimed $TITLE of new ..." newspaper dialog
// (also for other civs).
public class ForceGovernment(GameScreen gameScreen) : CheatCommand(gameScreen, CommandIds.CheatForceGovernment, [new Shortcut(Key.F7, shift: true)])
{
    private CivDialog? _selectTribeDialog;
    private CivDialog? _chooseGovtDialog;
    private Civilization? _targetCiv;
    private List<Civilization> _civs = [];
    private Government[] Governments => GameScreen.Game.Rules.Governments;

    public override void Action()
    {
        // TODO: Refactor "Pick A Player" selector as a common helper (also used by ChangeMoney, Edit King, etc.)
        _civs = GameScreen.Game.AllCivilizations.FindAll(c => c.Alive && c.PlayerType != PlayerType.Barbarians);
        _selectTribeDialog = new CivDialog(GameScreen.Main, new DialogElements(new PopupBox
        {
            Title = "Pick A Player",
            Options = _civs.Select(c => c.Adjective).ToArray(),
            // Starts on the player's own civ
            Default = Math.Max(0, _civs.IndexOf(GameScreen.Game.GetPlayerCiv)),
            Button = [Labels.Ok, Labels.Cancel]
        }), HandleClickSelectTribe);

        GameScreen.ShowDialog(_selectTribeDialog);
    }

    private void HandleClickSelectTribe(string button, int selection, IList<bool>? arg3, IDictionary<string, string>? arg4)
    {
        if (button == Labels.Ok)
        {
            _targetCiv = _civs[selection];

            _chooseGovtDialog = BuildChooseGovtDialog(_targetCiv.Government);
            GameScreen.CloseDialog(_selectTribeDialog);
            GameScreen.ShowDialog(_chooseGovtDialog);
        }
        else
        {
            GameScreen.CloseDialog(_selectTribeDialog);
        }
    }

    private CivDialog BuildChooseGovtDialog(int currentGovernment)
    {
        var governments = new PopupBox
        {
            Title = "Select Type of Government",
            Options = Governments.Select(g => g.Name).ToArray(),
            Default = currentGovernment,
            Button = [Labels.Ok, Labels.Cancel]
        };
        
        return new CivDialog(GameScreen.Main, new DialogElements(governments), HandleChooseGovt);
    }

    private void HandleChooseGovt(string button, int selectedIndex, IList<bool>? check,
        IDictionary<string, string>? textBoxes)
    {
        GameScreen.CloseDialog(_chooseGovtDialog);
        if (button != Labels.Ok || _targetCiv == null)
        {
            return;
        }

        var civ = _targetCiv;
        GameScreen.Game.ChangeGovernment(civ, selectedIndex);

        if (civ == GameScreen.Game.GetPlayerCiv)
        {
            // The newspaper follows once the rates have been set
            var taxWindow = new TaxRateWindow(GameScreen);
            GameScreen.AddDialogClosedAction(taxWindow, () => ShowNewGovernment(civ));
            GameScreen.ShowDialog(taxWindow);
        }
        else
        {
            // The tax rate window always belongs to the player's civ
            ShowNewGovernment(civ);
        }
    }

    private void ShowNewGovernment(Civilization civ) => GameScreen.ShowNewGovernment(civ);
}