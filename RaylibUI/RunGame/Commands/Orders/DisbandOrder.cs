using System.Collections.Generic;
using Civ2engine;
using Civ2engine.IO;
using JetBrains.Annotations;
using Model;
using Model.Controls;
using Model.Core.Units;
using Model.Input;

namespace RaylibUI.RunGame.Commands.Orders;

[UsedImplicitly]
public class DisbandOrder(GameScreen gameScreen) : Order(gameScreen, new Shortcut(Key.D, shift: true), CommandIds.DisbandOrder)
{
    public override bool Update()
    {
        return SetCommandState(GameScreen.Player.ActiveUnit != null ? CommandStatus.Normal : CommandStatus.Disabled);
    }

    public override void Action()
    {
        var unit = GameScreen.Player.ActiveUnit;
        if (unit == null) return;

        // Buttons are in game.txt order (No, Yes). No is selected by default; only Yes disbands the unit
        GameScreen.ShowPopup("DISBAND",
            handleButtonClick: (s, i, arg3, arg4) =>
            {
                if (i == 1)
                {
                    Disband(unit);
                }
            },
            replaceStrings: [unit.TypeDefinition.Name],
            options: [Labels.For(LabelIndex.No), Labels.For(LabelIndex.Yes)],
            selectedOption: 0,
            dialogImage: [new DialogUnit(unit) { Scale = 2f, Stacked = false, ShowShield = true }]);
    }

    private void Disband(Unit unit)
    {
        var game = GameScreen.Game;
        DisbandUnit(game, unit);
        game.ChooseNextUnit();
    }

    /// <summary>
    /// Removes the unit (and what it carries), adding shields when it's inside one of its owner's cities.
    /// </summary>
    public static void DisbandUnit(Model.Core.IGame game, Unit unit)
    {
        var tile = unit.CurrentLocation;

        // Inside one of its owner's cities, the unit is cashed in for half its build cost in shields
        // (the cost is in rows of the shield box)
        var city = tile.CityHere;
        if (city != null && city.Owner == unit.Owner)
        {
            city.ShieldsProgress += unit.Cost * game.Rules.Cosmic.RowsShieldBox / 2;
        }

        // Disbanding a ship destroys every unit it carries
        var dead = new List<Unit> { unit };
        dead.AddRange(unit.CarriedUnits);
        foreach (var deadUnit in dead)
        {
            deadUnit.Dead = true;
            tile.UnitsHere.Remove(deadUnit);
            deadUnit.InShip?.CarriedUnits.Remove(deadUnit);
        }
        unit.CarriedUnits.Clear();

        game.UpdateTiles([tile]);
    }
}
