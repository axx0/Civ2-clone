using Civ2engine;
using Civ2engine.Enums;
using Civ2engine.IO;
using Civ2engine.MapObjects;
using Civ2engine.UnitActions;
using JetBrains.Annotations;
using Model;
using Model.Constants;
using Model.Controls;
using Model.Core;
using Model.Core.Mapping;
using Model.Input;
using RaylibUI.RunGame.GameModes;
using RaylibUtils;

namespace RaylibUI.RunGame.Commands.Orders;


[UsedImplicitly]
public class BuildCity(GameScreen gameScreen) : Order(gameScreen, new Shortcut(Key.B), CommandIds.BuildCityOrder)
{
    private readonly LocalPlayer _player = gameScreen.Player;
    private const string CityName = "CityName";
    private readonly IUserInterface _active = gameScreen.Main.ActiveInterface;
    private readonly GameScreen _screen = gameScreen;

    public override bool Update()
    {
        var activeUnit = _player.ActiveUnit;

        if (activeUnit == null)
        {
            return SetCommandState(CommandStatus.Invalid);
        }

        var activeTile = activeUnit.CurrentLocation;
        if (activeUnit.AiRole != AiRoleType.Settle)
        {
            return SetCommandState(errorPopupKeyword: "ONLYSETTLERS",
                errorPopupImage: [new DialogUnitType(GameScreen.Game.Rules.UnitTypes[0]) { Scale = 2, ShowShield = false }]);   // Settlers
        }

        if (activeTile.Terrain.Impassable)
        {
            return SetCommandState();
        }

        if (activeTile.Type == TerrainType.Ocean)
        {
            return SetCommandState(errorPopupKeyword: "CITYATSEA");
        }

        var city = activeTile.CityHere ?? activeTile.Neighbours().FirstOrDefault(t => t.IsCityPresent)?.CityHere;
        if (city != null)
        {
            var cityImage = new DialogCity(city) { Scale = 2, ShowFlag = city.AnyUnitsPresent() };

            if (activeTile.CityHere != null)
            {
                // The size from rules.txt that cities can't be joined beyond
                ErrorNumbers = [GameScreen.Game.Rules.Cosmic.ToExceedCitySizeAqueductNeeded];
                return SetCommandState(
                    activeTile.CityHere.Size < GameScreen.Game.Rules.Cosmic.ToExceedCitySizeAqueductNeeded
                        ? CommandStatus.Normal
                        : CommandStatus.Disabled, Labels.For(LabelIndex.JoinCity), errorPopupKeyword: "ONLY10",
                    errorPopupImage: [cityImage]);
            }

            return SetCommandState(errorPopupKeyword: "ADJACENTCITY", errorPopupImage: [cityImage]);
        }

        return SetCommandState(CommandStatus.Normal);
    }

    public override void Action()
    {
        var activeUnit = _player.ActiveUnit;
        if (activeUnit == null)
        {
#if DEBUG
     throw new InvalidOperationException("Tried to build city when no unit was active");       
#endif
            return;
        }
        var city = activeUnit.CurrentLocation.CityHere;
        if (city != null)
        {
            city.GrowCity(GameScreen.Game);
            activeUnit.Dead = true;
            activeUnit.MovePointsLost = activeUnit.MaxMovePoints;
            GameScreen.Game.ChooseNextUnit();
        }
        else
        {
            var name = CityActions.GetCityName(_player.Civilization, GameScreen.Game);
            GameScreen.ShowPopup("NAMECITY", handleButtonClick: Build,
                textBoxes:
                [
                    new()
                    {
                        Index = 0,
                        InitialValue = name,
                        Name = CityName,
                        Width = 225
                    }
                ]);
        }
    }

    private void Build(string button, int selectedIndex, IList<bool>? check, IDictionary<string, string>? textBoxes)
    {
        if (textBoxes == null || button != Labels.Ok || !textBoxes.TryGetValue(CityName, out var name) ||
            _player.ActiveUnit == null)
        {
            return;
        }

        var settler = _player.ActiveUnit;
        var city = CityActions.BuildCity(settler, GameScreen.Game, name);
        GameScreen.Sounds.Play(SoundEvents.CityBuilt);

        // The settler disappears and the new city is shown before the next dialog appears
        // (the settler stays the active unit until the next one is chosen)
        if (GameScreen.Moving is MovingPieces moving)
        {
            moving.HiddenUnit = settler;
        }
        GameScreen.RefreshMapView();

        GameScreen.ShowPopup("FOUNDED", handleButtonClick: (dialogButton, _, _, _) =>
            {
                if (dialogButton == Labels.Ok)
                {
                    GameScreen.ShowCityWindow(city); // TODO: chose next unit after handling button click
                    GameScreen.Game.ChooseNextUnit();
                }
            },
            dialogImage: [new DialogPicture(_player.Civilization.Epoch < 2 ? "cityBuiltAncient" : "cityBuiltModern")],
            replaceStrings: new List<string>
                { name, GameScreen.Game.Date.GameYearString(GameScreen.Game.TurnNumber) });
    }
}