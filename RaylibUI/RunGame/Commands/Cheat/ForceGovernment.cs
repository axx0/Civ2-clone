using System.Diagnostics;
using Model.Input;
using Civ2engine;
using Civ2engine.IO;
using Model.Core;
using Model.Controls;
using Model.Core.GameRules;
using RaylibUI.RunGame.GameControls;

namespace RaylibUI.RunGame.Commands.Cheat;

// TODO:
// This functionally changes the government of a civ.
// The rates are brought within the new government's maximum. For the player's civ the tax rate window is shown,
// and after it is closed the "$LEADER proclaimed $TITLE of new ..." newspaper dialog (also played for other civs).
// After we implement the Revolution / standard government changes in normal gameplay, this cheat should reuse those dialogs.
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
        var newGovt = Governments[selectedIndex];
        civ.Government = selectedIndex;
        civ.LeaderTitle = civ.LeaderGender == 0 ? newGovt.TitleMale : newGovt.TitleFemale;
        civ.LimitRates(newGovt.MaxRatePercent);
        civ.ApplyGovernment(GameScreen.Game);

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

    private void ShowNewGovernment(Civilization civ)
    {
        var government = Governments[civ.Government];
        // The government icons: Anarchy and Despotism share the first one. Not every interface has them (Test of Time doesn't yet).
        var image = GameScreen.Main.ActiveInterface.PicSources.ContainsKey("govtIcons")
            ? new List<DialogImage> { new DialogPicture("govtIcons", Math.Max(0, civ.Government - 1)) }
            : null;
        GameScreen.Sounds.Play(SoundEvents.NewGovernment);
        GameScreen.ShowPopup("NEWGOVT",
            replaceStrings: new List<string> { civ.LeaderName, civ.LeaderTitle, civ.Adjective, government.Name },
            dialogImage: image);
    }
}