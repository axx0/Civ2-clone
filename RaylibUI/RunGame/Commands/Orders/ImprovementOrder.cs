using Civ2engine;
using Civ2engine.Enums;
using Civ2engine.Terrains;
using Model;
using Model.Constants;
using Model.Core;
using Model.Controls;
using Model.Core.Mapping;

namespace RaylibUI.RunGame.Commands.Orders;

public class ImprovementOrder(TerrainImprovement improvement, GameScreen gameScreen, IGame game)
    : Order(gameScreen, Shortcut.Parse(improvement.Shortcut), GetCommandName(improvement), improvement.Name)
{
    private readonly LocalPlayer _player = gameScreen.Player;

    public override bool Update()
    {
        if (_player.ActiveUnit == null)
        {
            return SetCommandState(CommandStatus.Invalid);
        }

        if (_player.ActiveUnit.AiRole != AiRoleType.Settle)
        {
            return SetCommandState(CommandStatus.Invalid, errorPopupKeyword: "ONLYSETTLERS");
        }

        var canBeBuilt = TerrainImprovementFunctions.CanImprovementBeBuiltHere(_player.ActiveTile, improvement, _player.ActiveUnit.Owner);

        IList<DialogImage>? errorImage = canBeBuilt.ErrorPopup switch
        {
            "RAILROADS" => AdvanceIcon(AdvanceType.Railroad),
            "BRIDGES" => AdvanceIcon(AdvanceType.BridgeBuild),
            "RADIO" => AdvanceIcon(AdvanceType.Radio),
            "CONSTRUCTION" => AdvanceIcon(AdvanceType.Construct),
            "NOPOLLUTION" => [new DialogPicture("pollution") { Scale = 2 }],
            "FARMLAND" => AdvanceIcon(AdvanceType.Refrigerat),
            "ALREADYFARMLAND" or "ALREADYROAD" => [new DialogUnit(_player.ActiveUnit!) { Scale = 1.5f, Stacked = false }],
            _ => null
        };

        return SetCommandState(canBeBuilt.Enabled ? CommandStatus.Normal : CommandStatus.Disabled, canBeBuilt.CommandTitle, canBeBuilt.ErrorPopup, errorImage);
    }

    private IList<DialogImage> AdvanceIcon(AdvanceType advance)
    {
        var advanceIcon = GameScreen.Main.ActiveInterface.GetAdvanceImage(game.Rules.Advances[(int)advance])!;
        return [new DialogSourceImage(advanceIcon) { Scale = 2 }];
    }

    public override void Action()
    {
        _player.ActiveUnit?.Build(improvement);
        game.CheckConstruction(_player.ActiveTile, improvement);
        game.ChooseNextUnit();
    }

    private static string GetCommandName(TerrainImprovement improvement)
    {
        var baseId = CommandIds.BuildImprovementOrderNormal;
        if (improvement.Negative)
        {
            baseId = CommandIds.RemoveNegativeImprovementOrder;
        }else if (improvement.Foreground)
        {
            baseId = CommandIds.BuildImprovementOrderForeground;
        }
        return baseId + "_" + improvement.Name.ToUpperInvariant();
    }
}