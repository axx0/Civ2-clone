using Civ2engine;
using Civ2engine.Enums;
using Civ2engine.Events;
using Civ2engine.IO;
using Civ2engine.MapObjects;
using Model;
using Model.Core;
using Model.Controls;
using Model.Core.Cities;
using Model.Core.Mapping;
using Model.Core.Units;
using Raylib_CSharp.Windowing;
using Raylib_CSharp.Transformations;
using RaylibUI.RunGame.Commands.Orders;
using RaylibUI.RunGame.GameControls;
using RaylibUI.RunGame.GameControls.CityControls;
using RaylibUI.RunGame.GameControls.Mapping;
using RaylibUI.RunGame.GameControls.Menu;
using RaylibUI.RunGame.GameModes;
using RaylibUI.Initialization;
using Raylib_CSharp.Interact;

namespace RaylibUI.RunGame;

public class GameScreen : BaseScreen
{
    public Main Main { get; }
    public IGame Game { get; }
    public SoundManager Soundman { get; }

    /// <summary>
    /// Unit and game sounds of this game
    /// </summary>
    public GameSounds Sounds { get; }

    private readonly MinimapPanel _minimapPanel;
    private readonly MapControl _mapControl;
    private readonly StatusPanel _statusPanel;
    private readonly LocalPlayer _player;
    private readonly GameMenu _menu;
    private bool _ToTPanelLayout, _minimapGlobe, _showGrid;

    public IGameMode ActiveMode
    {
        get => _activeMode ??= ViewPiece;
        set
        {
            if (value.Activate())
            {
                _activeMode = value;

                // The panel shows the new mode's title and contents (the map's view may not rebuild them)
                _statusPanel?.Update();

                // The map shows the new mode's view (e.g. the blinking unit) straight away
                RefreshMapView();
            }
        }
    }

    public int MinimapHeight => _minimapGlobe ? MiniMapGlobeHeight : Math.Max(100, CurrentMap.YDim) + 38 + 11;
    public int MinimapWidth => _minimapGlobe ? MiniMapGlobeWidth : MiniMapNormalWidth;

    public int Zoom     // -7 (min) ... 8 (max), 0=std.
    {
        get => _zoom;
        set => _zoom = Math.Max(Math.Min(value, 8), -7);
    }
    public TileTextureCache TileCache { get; }

    /// <summary>Tiles of the city window's resource map: always the city owner's knowledge, never the revealed map</summary>
    public TileTextureCache CityTileCache { get; }
    
    public LocalPlayer Player => _player;

    public StatusPanel StatusPanel => _statusPanel;
    public bool ToTPanelLayout => _ToTPanelLayout;
    public bool MinimapGlobe => _minimapGlobe;
    public bool ShowGrid => _showGrid;
    public GameMenu MenuBar => _menu;
    public IGameMode Moving { get; }
    public IGameMode ViewPiece { get; }

    private const int MiniMapNormalWidth = 262;
    private const int MiniMapGlobeWidth = 134;
    private const int MiniMapGlobeHeight = 142;
    private IGameMode _activeMode;
    

    private int _zoom, _width, _height;

    public event EventHandler<MapEventArgs>? OnMapEvent = null;

    public GameScreen(Main main, IGame game, SoundManager soundman,IDictionary<string, string?>? viewData) : base(main)
    {
        TileCache = new TileTextureCache(this);
        CityTileCache = new TileTextureCache(this, ignoreReveal: true);
        Main = main;
        Game = game;
        Soundman = soundman;
        Sounds = new GameSounds(soundman, game, main.ActiveRuleSet?.Paths ?? []);

        if (viewData != null && viewData.TryGetValue("Zoom", out var value) && int.TryParse(value, out var zoom))
        {
            //Use the property to ensure range validation is run
            Zoom = zoom;
        }
        
        // Other players' turns run step by step from the frame loop (see RunTurnSteps), not all at once
        game.Scheduler.RunImmediately = false;

        Moving = new MovingPieces(this);
        ViewPiece = new ViewPiece(this);
        Processing = new ProcessingMode(this);

        var civ = game.GetPlayerCiv;
        _player = new LocalPlayer(this, civ);
        _player.OnUnitEvent += UnitEventForQueuedMoves;
        VisibleCivId = _player.Civilization.Id;
        game.ConnectPlayer(_player);

        _ToTPanelLayout = false;

        var commands = SetupCommands(game);
        var menuElements = main.ActiveInterface.ConfigureGameCommands(commands);
        _menu = new GameMenu(this, menuElements);
        _menu.GetPreferredWidth();

        if (Game.GetActiveCiv == Game.GetPlayerCiv)
        {
            ActiveMode = _player.ActiveUnit is not {MovePoints: > 0} ? ViewPiece : Moving;
        }
        else
        {
            ActiveMode = Processing;
        }
        
        _width = Window.GetScreenWidth();
        _height = Window.GetScreenHeight();
        
        var menuHeight = _menu.GetPreferredHeight();
        
        _statusPanel = new StatusPanel(this, game);
        _minimapPanel = new MinimapPanel(this, game, _player);

        _ToTPanelLayout = commands.Any(c => c.Id == CommandIds.MapLayoutToggle && c.Command is not null);   // Command for map layout change only in ToT
        _minimapGlobe = _ToTPanelLayout;
        var mapWidth = _width - MinimapWidth;
        var mapRect = new Rectangle(0, menuHeight, mapWidth, _height - menuHeight);
        if (_ToTPanelLayout)
        {
            mapWidth = _width;
            mapRect = new Rectangle(0, menuHeight + MinimapHeight, mapWidth, _height - menuHeight - MinimapHeight);
        }
        _mapControl = new MapControl(this, game, mapRect, _player);

        // The order of these is important as MapControl can overdraw so must be drawn first
        Controls.Add(_mapControl);
        Controls.Add(_menu);
        Controls.Add(_minimapPanel);
        Controls.Add(_statusPanel);

        var lookup = new Dictionary<Shortcut, IList<IGameCommand>>();
        foreach (var command in commands)
        {
            foreach (var shortcut in command.ActivationKeys)
            {
                if (shortcut.Equals(Shortcut.None)) continue;
                
                if (lookup.ContainsKey(shortcut))
                {
                        lookup[shortcut].Add(command);
                }
                else
                {
                    lookup.Add(shortcut, new List<IGameCommand> { command});
                }
            }
        }

        GameCommands = lookup;
    }

    public override int Width => _width;
    public override int Height => _height;

    private Dictionary<Shortcut, IList<IGameCommand>> GameCommands { get; }

    private void TryExecuteCommand(IList<IGameCommand> commands)
    {
        foreach (var command in commands)
        {
            command.Update();
        }

        var activeCommand = commands.MinBy(c => c.Status);

        if (activeCommand == null || activeCommand.Status == CommandStatus.Invalid) return;

        if (activeCommand.Status <= CommandStatus.Default)
        {
            activeCommand.Action();
        }
        else
        {
            ShowPopup(activeCommand.ErrorDialog, replaceNumbers: activeCommand.ErrorNumbers, dialogImage: activeCommand.ErrorImage);
        }
    }

    public ProcessingMode Processing { get; }
    public Map CurrentMap => Player.ActiveTile.Map;

    /// <summary>
    /// The CivId of the currently displayed map normally the same as the player civId but can be changed via reveal map
    /// </summary>
    public int VisibleCivId { get; set; }

    public MapControl MapControl => _mapControl;

    public override void OnKeyPress(KeyboardKey key)
    {
        if (key is KeyboardKey.LeftAlt or KeyboardKey.RightAlt)
        {
            // Opens the first menu (and remembers the current focus for when the menu closes)
            MenuBar.Open(0);
            return;
        }
        var command = new Shortcut(key.ToModelKey(), Input.IsKeyDown(KeyboardKey.RightShift) ||
                                        Input.IsKeyDown(KeyboardKey.LeftShift)
            , Input.IsKeyDown(KeyboardKey.LeftControl) ||
              Input.IsKeyDown(KeyboardKey.RightControl)
        );

        if (!ActiveMode.HandleKeyPress(command) && GameCommands.ContainsKey(command))
        {
            TryExecuteCommand(GameCommands[command]);
        }
        
    }

    public override void InterfaceChanged(SoundManager man)
    {
        //Some of the initialization logic should be here.... not sure exactly what currently this shouldn't ce called
    }

    public override void Resize(int width, int height)
    {
        _width = width;
        _height = height;
        GetPanelBounds(width, height);
        base.Resize(width, height);
    }

    private void GetPanelBounds(int width, int height)
    {
        _menu.GetPreferredWidth();
        var menuHeight = _menu.GetPreferredHeight();
        var mapWidth = width - MinimapWidth;
        var mapControlRect = new Rectangle(0, menuHeight, mapWidth, height - menuHeight);
        var minimapRect = new Rectangle(mapWidth, menuHeight, MinimapWidth, MinimapHeight);
        var statusRect = new Rectangle(mapWidth, MinimapHeight + menuHeight, MinimapWidth, height - MinimapHeight - menuHeight);
        if (_ToTPanelLayout)
        {
            mapWidth = width;
            mapControlRect = new Rectangle(0, menuHeight + MiniMapGlobeHeight, mapWidth, height - menuHeight - MiniMapGlobeHeight);
            minimapRect = new Rectangle(mapWidth - MinimapWidth, menuHeight, MinimapWidth, MinimapHeight);
            statusRect = new Rectangle(0, menuHeight, mapWidth - MinimapWidth, MiniMapGlobeHeight);
        }
        _menu.Location = new(0, 0);
        _menu.Width = width;
        _menu.Height = height;
        _mapControl.Location = new(mapControlRect.X, mapControlRect.Y);
        _mapControl.Width = (int)mapControlRect.Width;
        _mapControl.Height = (int)mapControlRect.Height;
        _minimapPanel.Location = new(minimapRect.X, minimapRect.Y);
        _minimapPanel.Width = (int)minimapRect.Width;
        _minimapPanel.Height = (int)minimapRect.Height;
        _statusPanel.Location = new(statusRect.X, statusRect.Y);
        _statusPanel.Width = (int)statusRect.Width;
        _statusPanel.Height = (int)statusRect.Height;
    }

    /// <summary>
    /// "$LEADER proclaimed $TITLE of new $ADJECTIVE $GOVERNMENT!" with the sound and the icon of the government
    /// (Anarchy and Despotism share the first icon; not every interface has the icons, Test of Time doesn't yet).
    /// </summary>
    public void ShowNewGovernment(Civilization civ)
    {
        var government = Game.Rules.Governments[civ.Government];
        Sounds.Play(SoundEvents.NewGovernment);
        ShowPopup("NEWGOVT",
            replaceStrings: new List<string> { civ.LeaderName, civ.LeaderTitle, civ.Adjective, government.Name },
            dialogImage: GovernmentIcon(civ.Government));
    }

    /// <summary>
    /// The icon of a government for a dialog (Anarchy and Despotism share the first one), null in an interface without the icons
    /// </summary>
    public List<DialogImage>? GovernmentIcon(int government, float scale = 1f) =>
        Main.ActiveInterface.PicSources.ContainsKey("govtIcons")
            ? [new DialogPicture("govtIcons", Math.Max(0, government - 1)) { Scale = scale }]
            : null;

    /// <summary>
    /// "The $TRIBE are revolting!"; when the player has closed it the revolution starts (Anarchy)
    /// </summary>
    public void ShowStartRevolution(Civilization civ)
    {
        void Start()
        {
            Game.StartRevolution(civ);
            StatusPanel.Update();
            ForceRedraw();
        }

        if (MainWindow.ActiveInterface.GetDialog("STARTREV") == null)
        {
            Start();
            return;
        }

        ShowPopup("STARTREV", (_, _, _, _) => Start(), replaceStrings: [civ.TribeName],
            dialogImage: MainWindow.ActiveInterface.PicSources.ContainsKey("backgroundImageSmall2")
                ? [new DialogPicture("backgroundImageSmall2")]
                : null);
    }

    public void ShowCityDialog(string dialog, City city, IList<string>? replaceStrings = null,
        IList<int>? replaceNumbers = null, IList<DialogImage>? dialogImage = null, int? selectedOption = null)
    {
        replaceStrings ??= new List<string>
            { city.Name, city.ItemInProduction.GetDescription(), city.Owner.Adjective, Labels.For(LabelIndex.builds) };
        QueueTurnDialog(() => ShowPopup(dialog,
            handleButtonClick: (s, i, arg3, arg4) =>
            {
                if (i == 0)
                {
                    ShowCityWindow(city);
                }
            },
            replaceNumbers: replaceNumbers,
            options: [Labels.For(LabelIndex.ZoomToCity), Labels.For(LabelIndex.Continue)],
            replaceStrings: replaceStrings,
            dialogImage: dialogImage,
            selectedOption: selectedOption));
    }

    /// <summary>
    /// Dialogs about the cities (and research) that come up while the player's cities are processed, in order
    /// </summary>
    private readonly Queue<Action> _turnDialogs = new();

    /// <summary>
    /// Holds the turn steps, so the next city isn't processed until the dialogs of this one have been dealt with
    /// </summary>
    private Action? _releaseTurnSteps;

    /// <summary>
    /// Show a dialog of the city processing once every dialog before it has been closed (never on top of another).
    /// The game waits for it: the next city is only processed after all of these dialogs are closed.
    /// </summary>
    public void QueueTurnDialog(Action show)
    {
        _turnDialogs.Enqueue(show);
        _releaseTurnSteps ??= Game.Scheduler.Hold();
    }

    /// <summary>
    /// Shows the next queued dialog when nothing else is open, and lets the game go on when there are none left
    /// </summary>
    private void ShowQueuedTurnDialogs()
    {
        if (IsAnimating || HasDialogs || _waitingDialogs.Count > 0) return;

        if (_turnDialogs.Count > 0)
        {
            // The map shows the state of the cities (e.g. disorder) as it is now
            MapControl.ForceRedraw = true;
            _turnDialogs.Dequeue()();
        }
        else if (_releaseTurnSteps != null)
        {
            var release = _releaseTurnSteps;
            _releaseTurnSteps = null;
            release();
        }
    }

    private readonly Dictionary<IControlLayout, Action> _dialogClosedActions = new();

    /// <param name="onClosed">Called once the city window has been closed (or at once when it doesn't open)</param>
    /// <summary>
    /// Run something once this dialog has been closed (after anything already registered for it).
    /// </summary>
    public void AddDialogClosedAction(IControlLayout dialog, Action onClosed)
    {
        _dialogClosedActions[dialog] = _dialogClosedActions.TryGetValue(dialog, out var existing)
            ? () => { existing(); onClosed(); }
            : onClosed;
    }

    public void ShowCityWindow(City city, Action? onClosed = null)
    {
        // Only cities of the civ whose view is shown can be opened, unless the entire map is revealed
        if (!city.Location.Map.MapRevealed && city.OwnerId != VisibleCivId)
        {
            onClosed?.Invoke();
            return;
        }

        var cityDialog = new CityWindow(this, city);
        if (onClosed != null)
        {
            _dialogClosedActions[cityDialog] = onClosed;
        }
        ShowDialog(cityDialog);
    }

    public void TriggerMapEvent(MapEventArgs args)
    {
        OnMapEvent?.Invoke(this, args);
    }
    
    public bool ActivateUnits(Tile tile)
    {
        var unitsHere = tile.UnitsHere;
        if (unitsHere.Count == 0)
        {
            Game.ActivePlayer.ActiveTile = tile;
            return true;
        }

        var ownUnits = unitsHere.Where(u => u.Owner == _player.Civilization).ToList();
        if (ownUnits.Count > 1)
        {
            SelectUnitDialog? selectUnitDialog = null;
            selectUnitDialog = new SelectUnitDialog(Main, ownUnits, chosen =>
            {
                CloseDialog(selectUnitDialog);
                if (chosen != null)
                {
                    ActivateUnit(chosen);
                }
                else
                {
                    Game.ActivePlayer.ActiveTile = tile;
                    ActiveMode = ViewPiece;
                }
            });
            ShowDialog(selectUnitDialog);
            return true;
        }

        ActivateUnit(unitsHere[0]);
        return true;
    }

    public void ActivateUnit(Unit unit)
    {
        if (!unit.TurnEnded)
        {
            _player.ActiveUnit = unit;
        }

        unit.Order = (int)OrderType.NoOrders; // Always clear order when clicked, no matter if the unit is activated
        ActiveMode = Moving;
    }

    public void ForceRedraw()
    {
        _mapControl.ForceRedraw = true;
    }

    private IList<IGameCommand> SetupCommands(IGame game)
    {
        var commandInterface = typeof(IGameCommand);
        var improvementCommand = typeof(ImprovementOrder);
        var args = new object[] { this };
        var improvements = game.TerrainImprovements.Values;
        var commands = AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(a => a.GetTypes())
            .Where(t => t != commandInterface && commandInterface.IsAssignableFrom(t) && !t.IsAbstract &&
                        t != improvementCommand)
            .Select(t => Activator.CreateInstance(t, args: args)).OfType<IGameCommand>()
            .Concat(improvements.Select(i => new ImprovementOrder(i, this, game))).ToList();

        return commands;
    }
    
    

    public void ShowPopup(string dialogName,
        Action<string, int, IList<bool>?, IDictionary<string, string>?>? handleButtonClick = null,
        IList<int>? replaceNumbers = null,
        IList<string>? replaceStrings = null,
        IList<bool>? checkboxStates = null,
        List<string>? options = null,
        List<TextBoxDefinition>? textBoxes = null,
        IList<DialogImage>? dialogImage = null,
        ListboxDefinition? listBox = null,
        IList<string>? extraOptions = null,
        int? selectedOption = null,
        IList<string>? extraButtons = null,
        bool showCancel = true)
    {
        var popupBox = MainWindow.ActiveInterface.GetDialog(dialogName);
        if (popupBox != null)
        {
            var dialog = new DialogElements(popupBox);
            if (options != null)
            {
                dialog.OptionsDef = new()
                {
                    Texts = options
                };
                // The new definition doesn't know the popup's @checkbox flag (it is only copied when the popup has its own @options)
                if (popupBox.Checkbox)
                {
                    dialog.OptionsDef.IsCheckbox = true;
                }
            }
            if (extraOptions != null && dialog.OptionsDef?.Texts != null)
            {
                // Options of our own added after the ones from the game's text files
                dialog.OptionsDef.Texts = dialog.OptionsDef.Texts.Concat(extraOptions).ToList();
            }
            if (selectedOption != null)
            {
                dialog.OptionsDef ??= new();
                dialog.OptionsDef.SelectedId = selectedOption;
            }
            if (extraButtons is { Count: > 0 })
            {
                // Buttons of our own go just before OK. The list is copied since the dialog definition is shared.
                var buttons = (dialog.Button ?? []).ToList();
                var okIndex = buttons.FindIndex(b => string.Equals(b, Labels.Ok, StringComparison.OrdinalIgnoreCase));
                buttons.InsertRange(okIndex < 0 ? buttons.Count : okIndex, extraButtons);
                dialog.Button = buttons;
            }
            if (!showCancel)
            {
                // Popups with options get a Cancel button from the reader; the definition is shared, so work on a copy
                dialog.Button = (dialog.Button ?? []).Where(b => !string.Equals(b, Labels.Cancel, StringComparison.OrdinalIgnoreCase)).ToList();
            }
            if (checkboxStates != null)
            {
                // A popup without its own option list (e.g. in Test of Time) must not crash here
                dialog.OptionsDef ??= new();
                dialog.OptionsDef.CheckboxStates = checkboxStates;
            }
            if (replaceNumbers != null)
            {
                dialog.ReplaceNumbers = replaceNumbers;
            }
            if (replaceStrings != null)
            {
                dialog.ReplaceStrings = replaceStrings;
            }
            if (textBoxes != null)
            {
                dialog.TextBoxes = textBoxes;
            }
            if (dialogImage != null)
            {
                dialog.Image = dialogImage;
            }
            if (listBox != null)
            {
                dialog.ListboxDef = listBox;
            }
            // Each popup closes itself and calls its own handler, so popups waiting for an animation to end
            // (or shown on top of each other) don't mix up their handlers
            CivDialog? popup = null;
            popup = new CivDialog(MainWindow, dialog, (button, index, checkboxes, textBoxes) =>
            {
                CloseDialog(popup);
                handleButtonClick?.Invoke(button, index, checkboxes, textBoxes);
            });
            ShowDialog(popup, stack: true);
        }
    }

    /// <summary>
    /// Zoom (0.5, 1 or 1.5) the city window was last left at, so the next one opens the same size
    /// </summary>
    public float CityWindowScale { get; set; } = 1.0f;

    /// <summary>
    /// Shows a dialog with text of our own (one centred line per entry, an OK button) that isn't in the game's text
    /// files. The dialog is as wide as its text, so a picture is not far from it.
    /// </summary>
    public void ShowTextPopup(string title, IList<string> lines, IList<DialogImage>? dialogImage = null)
    {
        var dialog = new DialogElements(new PopupBox
        {
            Title = title,
            // Width 1 means no minimum: the width comes from the longest line (without it the dialog is 660 px wide)
            Width = 1,
            Text = lines.ToList(),
            LineStyles = lines.Select(_ => TextStyles.Centered).ToList(),
            Button = [Labels.Ok]
        })
        {
            Image = dialogImage
        };
        CivDialog? popup = null;
        popup = new CivDialog(MainWindow, dialog, (_, _, _, _) => CloseDialog(popup));
        ShowDialog(popup, stack: true);
    }

    /// <summary>
    /// Show the active mode's map view now (when the map isn't playing a move or attack)
    /// </summary>
    public void RefreshMapView() => _mapControl?.RefreshIdleView();

    public void ClearMapCentre() => _mapControl?.ClearCentre();

    /// <summary>
    /// A dialog (or the menu bar's dropdown) is open
    /// </summary>
    public bool IsDialogOpen => HasDialogs;

    /// <summary>
    /// A dialog is open or waiting for an event to end before it is shown
    /// </summary>
    public bool HasPendingDialogs => HasDialogs || _waitingDialogs.Count > 0;

    /// <summary>
    /// A unit move or attack is playing on the map
    /// </summary>
    public bool IsAnimating => _mapControl?.IsAnimating ?? false;

    /// <summary>
    /// The map, menu bar and panels don't respond while a move or attack plays and during other players' turns
    /// (dialogs still do)
    /// </summary>
    public override bool IsInputBlocked => IsAnimating || ActiveMode == Processing || Game.Scheduler.HasPendingSteps;

    /// <summary>
    /// The menu bar can't be used while input is blocked or a dialog is open.
    /// An open menu dropdown doesn't count: the menu bar is in use then.
    /// </summary>
    public bool IsMenuBarBlocked => IsInputBlocked || Dialogs.Any(d => d is not DropdownMenu);

    /// <summary>
    /// Dialogs that came up during an animation; they are shown once it has finished
    /// </summary>
    private readonly List<(IControlLayout Dialog, bool Stack)> _waitingDialogs = new();

    /// <summary>
    /// Longest time per frame spent on other players' turn steps, so the window stays responsive
    /// </summary>
    private const double TurnStepBudgetMs = 8;

    /// <summary>
    /// Run waiting turn steps (other players' unit actions, switching civs). Steps stop for the frame when one
    /// starts an animation (e.g. an enemy unit you can see moving) or a dialog, and carry on once it's over,
    /// so what's shown always matches the game. Steps you can't see run quickly, several per frame.
    /// </summary>
    private void RunTurnSteps()
    {
        var scheduler = Game.Scheduler;
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        while (!IsAnimating && !HasDialogs && _waitingDialogs.Count == 0 &&
               System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds < TurnStepBudgetMs)
        {
            UpdateProcessingMode();
            if (!scheduler.RunNext()) break;
        }

        UpdateProcessingMode();
    }

    /// <summary>
    /// Other players' turns run in Processing mode (map, menu bar and panels don't respond).
    /// Our own turn leaves it when its first unit is activated (Moving) or it waits at the end (View piece).
    /// </summary>
    private void UpdateProcessingMode()
    {
        if (Game.GetActiveCiv != Game.GetPlayerCiv && ActiveMode != Processing)
        {
            ClearQueuedMoves();
            ActiveMode = Processing;
        }
    }

    /// <summary>
    /// Movement keys pressed while a unit was sliding; played one by one, each after the previous slide
    /// </summary>
    private readonly Queue<Shortcut> _queuedMoves = new();

    /// <summary>
    /// Unit the queued keys were pressed for; they never move another unit
    /// </summary>
    private Unit? _queuedMovesUnit;

    private const int MaxQueuedMoves = 8;

    private void ClearQueuedMoves()
    {
        _queuedMoves.Clear();
        _queuedMovesUnit = null;
    }

    protected override void OnBlockedKeyPress(KeyboardKey key)
    {
        if (!IsAnimating || ActiveMode != Moving || Moving is not MovingPieces moving) return;

        var shortcut = new Shortcut(key.ToModelKey(),
            Input.IsKeyDown(KeyboardKey.RightShift) || Input.IsKeyDown(KeyboardKey.LeftShift),
            Input.IsKeyDown(KeyboardKey.LeftControl) || Input.IsKeyDown(KeyboardKey.RightControl));
        if (!moving.IsMovementKey(shortcut) || _queuedMoves.Count >= MaxQueuedMoves) return;

        if (_queuedMoves.Count == 0)
        {
            _queuedMovesUnit = _player.ActiveUnit;
        }
        _queuedMoves.Enqueue(shortcut);
    }

    /// <summary>
    /// Play the next queued move once the map is idle and no dialog is open
    /// </summary>
    private void PlayQueuedMove()
    {
        if (_queuedMoves.Count == 0 || IsInputBlocked || HasDialogs) return;

        // Only for the unit the keys were pressed for, and only while still moving pieces
        if (ActiveMode != Moving || _player.ActiveUnit == null || _player.ActiveUnit != _queuedMovesUnit)
        {
            ClearQueuedMoves();
            return;
        }

        var shortcut = _queuedMoves.Dequeue();
        ActiveMode.HandleKeyPress(shortcut);
    }

    private void UnitEventForQueuedMoves(object? sender, UnitEventArgs e)
    {
        // A blocked move (zone of control, enemy in the way, ...) or a fight stops the remaining moves
        if (e.EventType is UnitEventType.MovementBlocked or UnitEventType.Attack)
        {
            ClearQueuedMoves();
        }

        // Unit tried to move off the edge of a map
        if (e is MovementBlockedEventArgs { Reason: BlockedReason.EdgeOfMap })
        {
            ShowPopup("NOTONMAP", dialogImage: [new DialogPicture("backgroundImageSmall1")]);
        }

        // A unit with attack strength 0 (settlers, caravans, ...) tried to attack
        if (e is MovementBlockedEventArgs { Reason: BlockedReason.ZeroAttackStrength })
        {
            ShowPopup("NONCOMBAT", dialogImage: [new DialogPicture("backgroundImageSmall2")]);
        }
    }

    public override void ShowDialog(IControlLayout dialog, bool stack = false)
    {
        // Any dialog (goody hut, city event, message...) stops the remaining queued moves
        if (dialog is not DropdownMenu)
        {
            ClearQueuedMoves();
        }

        // Popups (e.g. a goody hut) appear after the unit has finished moving, never during the animation.
        // The menu's dropdown is excluded: it's part of the menu bar, which is blocked while animating anyway.
        if (IsAnimating && dialog is not DropdownMenu)
        {
            _waitingDialogs.Add((dialog, stack));
            return;
        }

        base.ShowDialog(dialog, stack);
    }

    public override void CloseDialog(IControlLayout? dialog)
    {
        _waitingDialogs.RemoveAll(w => w.Dialog == dialog);
        base.CloseDialog(dialog);
        if (dialog != null && _dialogClosedActions.Remove(dialog, out var onClosed))
        {
            onClosed();
        }
    }

    public override void Draw(bool pulse)
    {
        if (IsInputBlocked)
        {
            // A menu left open would still take clicks
            _menu.Close();
        }

        // The menu bar is disabled while input is blocked or a dialog is open.
        // Only set on a change: disabling also moves the focus out of the menu bar.
        var menuEnabled = !IsMenuBarBlocked;
        if (_menu.Enabled != menuEnabled)
        {
            _menu.Enabled = menuEnabled;
        }

        if (!IsAnimating && _waitingDialogs.Count > 0)
        {
            var waiting = _waitingDialogs.ToList();
            _waitingDialogs.Clear();
            foreach (var (dialog, stack) in waiting)
            {
                base.ShowDialog(dialog, stack);
            }
        }

        ShowQueuedTurnDialogs();
        RunTurnSteps();
        PlayQueuedMove();

        base.Draw(pulse);
    }

    public void ToggleMapLayout()
    {
        _ToTPanelLayout = !_ToTPanelLayout;
        _minimapGlobe = _ToTPanelLayout;
        Resize(Window.GetScreenWidth(), Window.GetScreenHeight());
    }

    public void RemoveGlobe()
    {
        _minimapGlobe = false;
        Resize(Window.GetScreenWidth(), Window.GetScreenHeight());
    }

    public void ShowGlobe()
    {
        _minimapGlobe = true;
        Resize(Window.GetScreenWidth(), Window.GetScreenHeight());
    }

    public void ShowMapGrid()
    {
        _showGrid = !_showGrid;
        ForceRedraw();
    }

    public void TurnStarting(int turnNumber)
    {
        _statusPanel.Update();
        MapControl.ForceRedraw = true;
    }
}