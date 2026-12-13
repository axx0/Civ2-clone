using Model.Input;
using Civ2engine;
using Civ2engine.IO;
using Model.Controls;
using JetBrains.Annotations;
using Model.Core;
using Model.Core.Mapping;

namespace RaylibUI.RunGame.Commands.Cheat;

[UsedImplicitly]
public class RevealMap(GameScreen gameScreen) : AlwaysOnCommand(gameScreen, CommandIds.CheatRevealMapCommand, [new Shortcut(Key.F2, shift: true)])
{
    private CivDialog? _revealMapDialog;
    private Tile? _cachedActive;

    public override void Action()
    {
        var allLabel = Labels.For(LabelIndex.EntireMap);
        var noSpecial = Labels.For(LabelIndex.NoSpecialView);
        
        var civCount = GameScreen.Game.AllCivilizations.Count;
        var elements = new DialogElements(new PopupBox
        {
            Title = "Reveal Map",
            Options = GameScreen.Game.AllCivilizations.Select(c => c.Adjective).Concat<string>([allLabel, noSpecial]).ToArray(),
            Button = [Labels.Ok, Labels.Cancel]
        });

        // Opens on "Entire map" unless the whole map is already shown; then on "No special view" (the active civ's view)
        elements.OptionsDef ??= new();
        elements.OptionsDef.SelectedId = GameScreen.CurrentMap.MapRevealed ? civCount + 1 : civCount;

        _revealMapDialog = new CivDialog(GameScreen.Main, elements, HandleButtonClick);
        
        GameScreen.ShowDialog(_revealMapDialog);
    }

    private void HandleButtonClick(string button, int selection, IList<bool>? arg3, IDictionary<string, string>? arg4)
    {
        if (button == Labels.Ok && (selection != GameScreen.VisibleCivId || GameScreen.CurrentMap.MapRevealed))
        {
            foreach (var map in GameScreen.Game.Maps)
            {
                map.MapRevealed = selection == GameScreen.Game.AllCivilizations.Count;
            }
            GameScreen.ActiveMode = GameScreen.ViewPiece;
        
            var civId = selection < GameScreen.Game.AllCivilizations.Count ? selection : GameScreen.Player.Civilization.Id;
            
            _cachedActive ??= GameScreen.Player.ActiveTile;

            if (civId == GameScreen.Player.Civilization.Id)
            {
                GameScreen.Player.ActiveTile = _cachedActive;
                _cachedActive = null;
            }
            else
            {
                GameScreen.Player.ActiveTile = GameScreen.Game.Players[civId].ActiveTile;
            }
            
            GameScreen.VisibleCivId = civId;
            GameScreen.TileCache.Clear();
            GameScreen.MapControl.ForceRedraw = true;
        }
        GameScreen.CloseDialog(_revealMapDialog);
    }
}