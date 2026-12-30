using System.Globalization;
using System.Numerics;
using Civ2engine;
using Civ2engine.Advances;
using Civ2engine.Enums;
using Civ2engine.Events;
using Civ2engine.IO;
using Civ2engine.MapObjects;
using Model.Controls;
using Model.Controls.Civilopedia;
using Model.Core;
using Model.Core.Advances;
using Model.Core.Cities;
using Model.Core.GoodyHuts.Outcomes;
using Model.Core.Mapping;
using Model.Core.Units;
using Model.Events;
using RaylibUI.RunGame.GameControls;
using RaylibUI.RunGame.GameControls.Civilopedia;
using Model.Core.Player;
using Model.Core.Production;

namespace RaylibUI.RunGame;

public class LocalPlayer : IPlayer
{
    private readonly GameScreen _gameScreen;

    public LocalPlayer(GameScreen gameScreen, Civilization civilization)
    {
        _gameScreen = gameScreen;
        Civilization = civilization;
    }

    public Civilization Civilization { get; }

    public Tile ActiveTile { get; set; }

    private Unit? _activeUnit;

    public Unit? ActiveUnit
    {
        get { return _activeUnit; }
        set
        {
            if (value == null)
            {
                _activeUnit = null;
            }
            else if (value is { TurnEnded: false, Dead: false } && value.Owner == Civilization)
            {
                if (value.CurrentLocation != null) ActiveTile = value.CurrentLocation;
                _activeUnit = value;
            }
            else
            {
#if DEBUG
                //     throw new NotSupportedException("Tried to set ended unit to active");
#endif
            }
        }
    }

    public void CivilDisorder(City city)
    {
        if (!_gameScreen.Game.Options.AnnounceCitiesInDisorder) return;

        // TODO: research which tech actually switches the disorder picture to the modern one
        var pictureKey = city.Owner.Epoch >= (int)EpochType.Modern ? "disorder,modern" : "disorder,ancient";
        var picSources = _gameScreen.MainWindow.ActiveInterface.PicSources;
        _gameScreen.Sounds.Play(SoundEvents.CivilDisorder);
        _gameScreen.ShowCityDialog("DISORDER", city,
            dialogImage: picSources.ContainsKey(pictureKey) ? [new DialogPicture(pictureKey)] : null);
    }

    public void OrderRestored(City city)
    {
        if (!_gameScreen.Game.Options.AnnounceOrderRestored) return;

        _gameScreen.ShowCityDialog("RESTORED", city);
    }

    public void WeLoveTheKingStarted(City city)
    {
        if (!_gameScreen.Game.Options.AnnounceWeLoveKingDay) return;

        _gameScreen.ShowCityDialog("WELOVEKING", city);
    }

    public void WeLoveTheKingCanceled(City city)
    {
        // Only announced when the start of the day is announced too
        if (!_gameScreen.Game.Options.AnnounceWeLoveKingDay) return;

        _gameScreen.ShowCityDialog("WEDONTLOVEKING", city);
    }

    public void CantMaintain(City city, Improvement cityImprovement)
    {
        _gameScreen.ShowCityDialog("INHOCK", city, [city.Name, cityImprovement.Name],
            [cityImprovement.Cost]);
    }

    public void SelectNewAdvance(List<Advance> researchPossibilities) =>
        ShowResearchChoice(researchPossibilities, advance => Civilization.ReseachingAdvance = advance.Index);

    public void SelectFreeAdvance(List<Advance> possibilities, Action<Advance> chosen) =>
        ShowResearchChoice(possibilities, chosen);

    private void ShowResearchChoice(List<Advance> researchPossibilities, Action<Advance> chosen)
    {
        var activeInterface = _gameScreen.Main.ActiveInterface;
        _gameScreen.QueueTurnDialog(() => _gameScreen.ShowPopup("RESEARCH", (s, i, arg3, arg4) =>
            {
                chosen(researchPossibilities[i]);
            }, replaceStrings: [activeInterface.GetScientistName(Civilization.Epoch)],
            listBox: new ListboxDefinition
            {
                VerticalScrollbar = false,
                Type = ListboxType.Default,
                Rows = 16,
                // Icons zigzag left/right in a two-icon-wide column (as in the production list); the names line up after it
                Groups = researchPossibilities.Select((a, i) => new ListboxGroup
                {
                    Elements = [new() { Icon = activeInterface.GetAdvanceImage(a), Width = 2 * 36 + 2, Xoffset = 36 * (i % 2) },
                                new() { Text = a.Name, Xoffset = 2 * 36 + 2 } ],
                    Height = 23
                }).ToList()
            }));
    }

    public void CantProduce(City city, IProductionOrder? newItem)
    {
        List<DialogImage>? images = null;
        if (city.ItemInProduction is Civ2engine.Production.BuildingProductionOrder)
        {
            var icon = city.ItemInProduction.GetIcon(_gameScreen.MainWindow.ActiveInterface);
            if (icon != null)
            {
                images = [new DialogSourceImage(icon) { Scale = 2f }];
            }
        }

        _gameScreen.ShowCityDialog("BADBUILD", city, dialogImage: images);
    }

    public void AdvanceFromGreatLibrary(Improvement library, int advance)
    {
        var game = _gameScreen.Game;
        var advanceSource = _gameScreen.MainWindow.ActiveInterface.GetAdvanceImage(game.Rules.Advances[advance]);
        IList<DialogImage>? images = advanceSource == null
            ? null
            : new List<DialogImage> { new DialogSourceImage(advanceSource) { Scale = 2f } };
        _gameScreen.QueueTurnDialog(() => _gameScreen.ShowTextPopup(" ",
            [$"{Civilization.TribeName} acquire {game.Rules.Advances[advance].Name} from the {library.Name}."], images));
    }

    public void PopulationMilestone(int milestone)
    {
        var picSources = _gameScreen.MainWindow.ActiveInterface.PicSources;
        // Game.txt numbers its strings from 1 here, so string 0 is not used
        _gameScreen.QueueTurnDialog(() => _gameScreen.ShowPopup("FERTILE",
            replaceStrings: ["", Civilization.Adjective, milestone.ToString("N0", CultureInfo.InvariantCulture)],
            dialogImage: picSources.ContainsKey("statueEagle")
                ? [new DialogPicture("statueEagle") { RecolourCivId = Civilization.Id }]
                : null));
    }

    public void ForeignWonderBuilt(City city, Improvement wonder)
    {
        _gameScreen.Sounds.PlayImprovement(wonder.Type);
        _gameScreen.QueueTurnDialog(() => _gameScreen.ShowPopup("BUILT2",
            replaceStrings: [city.Name, wonder.Name, city.Owner.Adjective, Labels.For(LabelIndex.builds), wonder.Name],
            dialogImage:
            [
                new DialogSourceImage(wonder.Icon ?? _gameScreen.MainWindow.ActiveInterface
                    .GetImprovementImage(wonder, _gameScreen.Game.Rules.FirstWonderIndex)) { Scale = 2f }
            ]));
    }

    public void ForeignWonderAlmostBuilt(City city, Improvement wonder)
    {
        _gameScreen.QueueTurnDialog(() => _gameScreen.ShowPopup("ALMOSTWONDER",
            replaceStrings: ["", city.Owner.TribeName, wonder.Name],
            dialogImage:
            [
                new DialogSourceImage(wonder.Icon ?? _gameScreen.MainWindow.ActiveInterface
                    .GetImprovementImage(wonder, _gameScreen.Game.Rules.FirstWonderIndex)) { Scale = 2f }
            ]));
    }

    public void MapRevealedByWonder(Improvement wonder)
    {
        _gameScreen.TileCache.Clear();
        _gameScreen.ForceRedraw();
        _gameScreen.QueueTurnDialog(() => _gameScreen.ShowPopup("ASTRONAUTS"));
    }

    public void WonderObsolete(Improvement wonder, int advance)
    {
        _gameScreen.QueueTurnDialog(() =>
        {
            var active = _gameScreen.MainWindow.ActiveInterface;
            var game = _gameScreen.Game;
            var advanceSource = active.GetAdvanceImage(game.Rules.Advances[advance]);
            var wonderSource = wonder.Icon ?? active.GetImprovementImage(wonder, game.Rules.FirstWonderIndex);

            // Tech icon on top, wonder icon under it (both 2x, 3 px apart), centred on each other
            const float scale = 2f;
            const float gap = 3f;
            var images = new List<DialogImage>();
            if (advanceSource != null)
            {
                var tech = TextureCache.GetImage(advanceSource);
                var icon = TextureCache.GetImage(wonderSource!);
                var width = Math.Max(tech.Width, icon.Width) * scale;
                images.Add(new DialogSourceImage(advanceSource)
                    { Scale = scale, Offset = new Vector2((width - tech.Width * scale) / 2f, 0) });
                images.Add(new DialogSourceImage(wonderSource!)
                {
                    Scale = scale,
                    Offset = new Vector2((width - icon.Width * scale) / 2f, tech.Height * scale + gap)
                });
            }
            else
            {
                images.Add(new DialogSourceImage(wonderSource!) { Scale = scale });
            }

            _gameScreen.ShowPopup("ENDWONDER", replaceStrings: [game.Rules.Advances[advance].Name, wonder.Name],
                dialogImage: images);
        });
    }

    public void CityProductionComplete(City city)
    {
        if (city.ItemInProduction is Civ2engine.Production.BuildingProductionOrder order)
        {
            _gameScreen.Sounds.PlayImprovement(Convert.ToInt32(order.Improvement.Type));
            _gameScreen.ShowCityDialog("BUILT", city, dialogImage:
            [
                new DialogSourceImage(order.Improvement.Icon ?? _gameScreen.MainWindow.ActiveInterface
                    .GetImprovementImage(order.Improvement, _gameScreen.Game.Rules.FirstWonderIndex)) { Scale = 2f }
            ]);
            return;
        }

        if (city.ItemInProduction is not Civ2engine.Production.UnitProductionOrder unitOrder ||
            !_gameScreen.Game.Options.ShowNonCombatUnitsBuilt)
        {
            return;
        }

        // Unit type IDs from RULES.TXT (@UNITS, counted from 0). Combat units get no popup.
        var unit = unitOrder.UnitDefinition;
        var unitPicture = new List<DialogImage> { new DialogUnitType(unit) { Scale = 2f, ShowShield = false } };
        switch (Convert.ToInt32(unit.Type))
        {
            case 0:   // Settlers
            case 1:   // Engineers
                _gameScreen.ShowCityDialog("BUILT", city, dialogImage: unitPicture);
                break;
            case 46:  // Diplomat
            case 47:  // Spy
                _gameScreen.ShowCityDialog("BUILT", city,
                    replaceStrings: [city.Name, unit.Name, city.Owner.Adjective, "commissions"],
                    dialogImage: unitPicture);
                break;
            case 48:  // Caravan
            case 49:  // Freight
                _gameScreen.QueueTurnDialog(() =>
                    _gameScreen.ShowPopup("CARAVANBUILT", replaceStrings: [city.Name, unit.Name]));
                break;
        }
    }

    public IInterfaceCommands Ui { get; }
    public List<Unit> WaitingList { get; } = new();

    public void NotifyImprovementEnabled(TerrainImprovement improvement, int level)
    {
        var dialogKey = improvement.Levels[level].EnabledMessage;
        if (!string.IsNullOrWhiteSpace(dialogKey))
        {
            Ui.ShowDialog(dialogKey);
        }
    }

    public void MapChanged(List<Tile> tiles)
    {
        // var t = tiles.SelectMany(t => t.Map.DirectNeighbours(t));

        var allTiles = tiles
            .Concat(tiles.SelectMany(t => t.Map.DirectNeighbours(t).Where(n => n.IsExplored(_gameScreen.VisibleCivId))))
            .Distinct();
        foreach (var tile in allTiles)
        {
            _gameScreen.TileCache.Redraw(tile, _gameScreen.VisibleCivId);
        }

        _gameScreen.ForceRedraw();
    }

    /// <summary>
    /// True when all units have moved and the game waits for the player to end the turn
    /// </summary>
    public bool IsWaitingAtEndOfTurn { get; private set; }

    public void WaitingAtEndOfTurn()
    {
        IsWaitingAtEndOfTurn = true;
        _gameScreen.ActiveMode = _gameScreen.ViewPiece;
        _gameScreen.StatusPanel.Update();
    }

    public void NotifyAdvanceResearched(int advance)
    {
        var activeInterface = _gameScreen.Main.ActiveInterface;
        var advanceSource = activeInterface.GetAdvanceImage(_gameScreen.Game.Rules.Advances[advance]);
        _gameScreen.QueueTurnDialog(() => _gameScreen.ShowPopup("CIVADVANCE",
            replaceStrings: new[]
            {
                Civilization.Adjective, activeInterface.GetScientistName(Civilization.Epoch),
                _gameScreen.Game.Rules.Advances[advance].Name
            },
            dialogImage: advanceSource == null
                ? null
                : new List<DialogImage> { new DialogSourceImage(advanceSource) { Scale = 2f } }));

        // Then the Civilopedia page of the advance (if the option is on), before the next research is chosen
        if (_gameScreen.Game.Options.CivilopediaForAdvances)
        {
            var rules = _gameScreen.Game.Rules;
            var id = CivilopediaWindow.IdOfAdvance(rules, rules.Advances[advance]);
            if (id >= 0)
            {
                _gameScreen.QueueTurnDialog(() => _gameScreen.ShowDialog(new CivilopediaWindow(_gameScreen,
                    new(CivilopediaInfoType.Advances, CivilopediaWindowType.Info, id))));
            }
        }

        OfferRevolution(advance);
    }

    /// <summary>
    /// The advance of a government was learned: the player can begin a revolution at once (AUTOMONARCHY for the first
    /// step away from Despotism, AUTOREV otherwise)
    /// </summary>
    private void OfferRevolution(int advance)
    {
        var game = _gameScreen.Game;
        var newGovernment = game.GovernmentEnabledBy(advance);
        if (newGovernment < 0) return;

        _gameScreen.QueueTurnDialog(() =>
        {
            // Dialogs queued before this one may have changed the situation (a revolution already begun)
            if (!game.CanStartRevolution(Civilization)) return;

            var governments = game.Rules.Governments;
            // The second option begins the revolution
            void Answered(string button, int option, IList<bool>? _, IDictionary<string, string>? _2)
            {
                if (button == Labels.Ok && option == 1) BeginRevolution();
            }

            if (newGovernment == (int)GovernmentType.Monarchy && Civilization.Government == (int)GovernmentType.Despotism)
            {
                _gameScreen.ShowPopup("AUTOMONARCHY", Answered, showCancel: false);
            }
            else
            {
                _gameScreen.ShowPopup("AUTOREV", Answered,
                    replaceStrings: [governments[newGovernment].Name, governments[Civilization.Government].Name],
                    showCancel: false);
            }
        });
    }

    private void BeginRevolution()
    {
        var game = _gameScreen.Game;
        if (game.IsOedoYear(game.TurnNumber))
        {
            // In an Oedo year the government changes without Anarchy
            game.ChooseGovernment(this);
        }
        else
        {
            _gameScreen.ShowStartRevolution(Civilization);
        }
    }

    public void SelectGovernment(List<int> governments, Action<int> chosen)
    {
        var rules = _gameScreen.Game.Rules.Governments;
        _gameScreen.QueueTurnDialog(() => _gameScreen.ShowPopup("PICKGOVT",
            (_, index, _, _) => chosen(governments[Math.Clamp(index, 0, governments.Count - 1)]),
            options: governments.Select(g => rules[g].Name).ToList(),
            showCancel: false));
    }

    public void GovernmentChanged()
    {
        // The newspaper follows once the rates have been set
        var taxWindow = new TaxRateWindow(_gameScreen);
        _gameScreen.AddDialogClosedAction(taxWindow, () => _gameScreen.ShowNewGovernment(Civilization));
        _gameScreen.ShowDialog(taxWindow);
        _gameScreen.StatusPanel.Update();
    }

    public void FoodShortage(City city)
    {
        _gameScreen.ShowCityDialog("FOODSHORTAGE", city);
    }

    public void CityGrowthHalted(City city, Improvement improvement)
    {
        if (!_gameScreen.Game.Options.WarnWhenCityGrowthHalted) return;

        var icon = improvement.Icon ?? _gameScreen.MainWindow.ActiveInterface
            .GetImprovementImage(improvement, _gameScreen.Game.Rules.FirstWonderIndex);
        _gameScreen.ShowCityDialog("FURTHERGROWTH", city, [city.Name, improvement.Name],
            dialogImage: icon == null ? null : [new DialogSourceImage(icon) { Scale = 2f }]);
    }

    public void CityDecrease(City city)
    {
        _gameScreen.ShowCityDialog("DECREASE", city);
    }

    public void TurnStart(int turnNumber)
    {
        IsWaitingAtEndOfTurn = false;
        _gameScreen.TurnStarting(turnNumber);
    }

    public void SetUnitActive(Unit? unit, bool move)
    {
        IsWaitingAtEndOfTurn = false;
        ActiveUnit = unit;
        if (_gameScreen.Game.GetActiveCiv == this.Civilization)
        {
            _gameScreen.ActiveMode = _gameScreen.Moving;
        }
    }

    public void UnitLost(Unit unit, Unit? killedBy)
    {
        //TODO: How do we use this
    }

    public void UnitLostAtSea(Unit unit)
    {
        _gameScreen.Sounds.PlayUnit(unit.Type, SoundEvents.LostAtSea);
        _gameScreen.ShowPopup("TRIREME",
            dialogImage: [new DialogUnit(unit) { Scale = 2f, Stacked = false, ShowShield = true }]);
    }

    public void UnitsUpgraded(IReadOnlyList<Unit> units, UnitDefinition from, Improvement wonder)
    {
        var upgradedType = units[0].TypeDefinition;
        _gameScreen.QueueTurnDialog(() => _gameScreen.ShowPopup("UPGRADE",
            replaceStrings: [from.Name, upgradedType.Name, wonder.Name],
            dialogImage: [new DialogUnitType(upgradedType) { Scale = 2f, ShowShield = false }]));
    }

    public void CityProductionUpgraded(City city, UnitDefinition from, UnitDefinition to)
    {
        _gameScreen.ShowCityDialog("UPGRADED", city, replaceStrings: [city.Name, from.Name, to.Name],
            dialogImage: [new DialogUnitType(to) { Scale = 2f, ShowShield = false }], selectedOption: 1);
    }

    public void UnitPromoted(Unit unit)
    {
        _gameScreen.ShowPopup("PROMOTED",
            replaceStrings: [unit.Name],
            dialogImage: [new DialogUnit(unit) { Scale = 2f, Stacked = false, ShowShield = true }]);
    }

    public void UnitsLost(List<Unit> deadUnits, Unit? killedBy)
    {
        // A stack of ours was wiped out by another civ's unit
        if (deadUnits.Count > 1 && killedBy != null && killedBy.Owner != Civilization &&
            deadUnits[0].Owner == Civilization)
        {
            _gameScreen.ShowPopup("MULTIPLELOSE", replaceNumbers: [deadUnits.Count]);
        }
    }

    public void UnitsDestroyed(List<Unit> deadUnits, Unit killer)
    {
        if (deadUnits.Count > 1)
        {
            _gameScreen.ShowPopup("MULTIPLEWIN", replaceNumbers: [deadUnits.Count]);
        }
    }

    public void UnitMoved(Unit unit, Tile tileTo, Tile tileFrom)
    {
        // Other players' moves are animated only when the "Show enemy moves" option is on, and only where we can
        // see them right now (the game also reports moves onto tiles we've only explored); other moves get no animation
        if (unit.Owner != Civilization &&
            (!_gameScreen.Game.Options.ShowEnemyMoves ||
             !tileFrom.Map.IsCurrentlyVisible(tileFrom, Civilization.Id) &&
             !tileTo.Map.IsCurrentlyVisible(tileTo, Civilization.Id)))
        {
            return;
        }

        OnUnitEvent?.Invoke(this, new MovementEventArgs(unit, tileFrom, tileTo));
    }

    public void CombatHappened(CombatEventArgs combatEventArgs)
    {
        OnUnitEvent?.Invoke(this, combatEventArgs);
    }

    public void MoveBlocked(Unit unit, BlockedReason blockedReason)
    {
        OnUnitEvent?.Invoke(this, new MovementBlockedEventArgs(unit, blockedReason));
    }

    public event EventHandler<UnitEventArgs> OnUnitEvent;

    public void GoodyHutTriggered(Unit unit, GoodyHutOutcomeResult outcome)
    {
        var args = new GoodyHutOutcomeEventArgs(unit, outcome);
        OnUnitEvent?.Invoke(this, args);

        var popupName = outcome.OutcomeType switch
        {
            "Gold" => "SURPRISEMETALS",
            "Scrolls" => "SURPRISESCROLLS",
            "Tribe" => "SURPRISENOMADS",
            "Barbarians" => "SURPRISEBARB",
            "AbandonedVillage" => "SURPRISENOTHING",
            "Mercenaries" => "SURPRISEMERCS",
            _ => "GOODYHUT_DEFAULT"
        };

        _gameScreen.ShowPopup(popupName, replaceNumbers: [50]);
    }

    public void SelectTechFromConquest(List<Advance> techs)
    {
        var advance = _gameScreen.Game.Random.ChooseFrom(techs);
        _gameScreen.Game.GiveAdvance(advance.Index, Civilization);
        
        //TODO: Show popup
    }

    public void CivDestroyed(Civilization destroyed, Civilization destroyer)
    {
        void ShowDestroyed() =>
            _gameScreen.ShowPopup("DESTROYED",
                replaceStrings: [destroyed.Adjective, destroyer.TribeName],
                dialogImage: _gameScreen.MainWindow.ActiveInterface.PicSources.ContainsKey("statueEagle")
                    ? [new DialogPicture("statueEagle") { RecolourCivId = destroyed.Id }]
                    : null);

        // Shown after the city capture dialog (and the captured city's window) have been closed
        if (_captureSequences > 0)
        {
            _afterCaptureSequence.Add(ShowDestroyed);
        }
        else
        {
            ShowDestroyed();
        }
    }

    /// <summary>
    /// Number of city capture dialogs (and city windows opened after them) still to be closed
    /// </summary>
    private int _captureSequences;
    private readonly List<Action> _afterCaptureSequence = [];

    private void EndCaptureSequence()
    {
        if (--_captureSequences > 0) return;

        _captureSequences = 0;
        var pending = _afterCaptureSequence.ToList();
        _afterCaptureSequence.Clear();
        pending.ForEach(show => show());
    }

    public void CityLost(City city, int goldPlundered)
    {
        //TODO: is game over?
        ShowCityCapturedPopup(city, goldPlundered);
    }

    public void CityCaptured(City city, int goldPlundered)
    {
        ShowCityCapturedPopup(city, goldPlundered, openCityWindow: true);
    }

    private void ShowCityCapturedPopup(City city, int goldPlundered, bool openCityWindow = false)
    {
        // TODO: research when the original game switches between the ancient and modern picture.
        // For now it follows the same rule as the city built dialog: modern from epoch 2 of the local player.
        var pictureKey = Civilization.Epoch < 2 ? "cityCapturedAncient" : "cityCapturedModern";
        var picSources = _gameScreen.MainWindow.ActiveInterface.PicSources;

        _gameScreen.Sounds.Play(SoundEvents.CityCaptured);

        // Only a dialog that exists can end the sequence
        var hasDialog = _gameScreen.MainWindow.ActiveInterface.GetDialog("CITYCAPTURE") != null;
        if (hasDialog) _captureSequences++;

        _gameScreen.ShowPopup("CITYCAPTURE",
            replaceStrings: [city.Name, city.Owner.TribeName, "", Labels.For(LabelIndex.capture)],
            replaceNumbers: [goldPlundered],
            handleButtonClick: (_, _, _, _) =>
            {
                // A destroyed city is no longer on the map
                if (openCityWindow && city.Location.CityHere == city)
                {
                    _gameScreen.ShowCityWindow(city, EndCaptureSequence);
                }
                else if (hasDialog)
                {
                    EndCaptureSequence();
                }
            },
            dialogImage: picSources.ContainsKey(pictureKey) ? [new DialogPicture(pictureKey)] : null);
    }
}