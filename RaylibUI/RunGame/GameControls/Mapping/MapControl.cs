using System.Numerics;
using Civ2engine;
using Civ2engine.Enums;
using Civ2engine.Events;
using Civ2engine.IO;
using Civ2engine.MapObjects;
using Raylib_CSharp.Transformations;
using Raylib_CSharp.Textures;
using RaylibUI.BasicTypes.Controls;
using RaylibUI.RunGame.GameControls.Mapping.Views;
using Model;
using Model.Core;
using Model.Core.Mapping;
using Model.Interface;
using Raylib_CSharp.Rendering;
using Raylib_CSharp.Colors;
using Raylib_CSharp.Fonts;
using Raylib_CSharp.Interact;
using RaylibUI.Controls;
using Raylib_CSharp.Collision;
using Raylib_CSharp;

namespace RaylibUI.RunGame.GameControls.Mapping;

public class MapControl : BaseControl
{
    public override bool CanFocus => true;
    private readonly GameScreen _gameScreen;
    private readonly IGame _game;
    private Texture2D? _backgroundImage;
    private int _viewWidth,_viewHeight;
    private Padding _padding;
    private HeaderLabel? _headerLabel;
    private IUserInterface _active;
    private Button _zoomInButton, _zoomOutButton;
    private float _zoomBtnScale;

    private readonly Queue<IGameView> _animationQueue = new();
    private IGameView _currentView;

    // Centre set by a CenterOnTile event. It only holds while the active tile is still the one it was set with.
    private Tile? _centreTile;
    private Tile? _centreAnchor;

    // Tile the next idle view has to centre on (minimap, Find City, zoom, right-click). Other redraws keep the
    // scroll position and only scroll when the view's tile is out of sight.
    private Tile? _recentreTile;

    /// <summary>
    /// The view the next idle view is built from: none when it has to centre on its tile
    /// </summary>
    private IGameView? PreviousViewForIdleView()
    {
        var recentre = _recentreTile != null && _recentreTile == ViewTile;
        _recentreTile = null;
        return recentre ? null : _currentView;
    }

    /// <summary>Tile the idle view centres on: the requested centre, otherwise the player's active tile</summary>
    private Tile ViewTile
    {
        get
        {
            var active = _gameScreen.Player.ActiveTile;
            if (_centreTile != null && _centreAnchor == active)
            {
                return _centreTile;
            }
            _centreTile = null;
            return active;
        }
    }

    /// <summary>
    /// A unit move or attack is playing or waiting to play
    /// </summary>
    public bool IsAnimating => !_currentView.IsDefault || _animationQueue.Count > 0;
    
    public MapControl(GameScreen gameScreen, IGame game, Rectangle initialBounds, LocalPlayer player) : base(gameScreen)
    {
        Location = new(initialBounds.X, initialBounds.Y);
        Width = (int)initialBounds.Width;
        Height = (int)initialBounds.Height;
        _currentBounds = initialBounds;
        _gameScreen = gameScreen;
        _game = game;
        _active = gameScreen.MainWindow.ActiveInterface;
        
        _headerLabel = new HeaderLabel(gameScreen, _active.Look, $"{_game.GetPlayerCiv.Adjective} {Labels.For(LabelIndex.Map)}", 
            fontSize: _active.Look.HeaderLabelFontSizeNormal);

        _padding = _active.GetPadding(_headerLabel?.TextSize.Y ?? 0, false);

        _zoomBtnScale = _padding.Top > 30 ? 1.4f : 1.0f;   // MGE=1.4f, ToT=1.0f
        _zoomInButton = new Button(Controller, String.Empty, backgroundImage: _active.PicSources["zoomIn"][0], imageScale: _zoomBtnScale);
        _zoomOutButton = new Button(Controller, String.Empty, backgroundImage: _active.PicSources["zoomOut"][0], imageScale: _zoomBtnScale);
        _zoomInButton.Click += (_, _) =>
        {
            if (_gameScreen.Zoom < 8)
                _gameScreen.TriggerMapEvent(new MapEventArgs(MapEventType.ZoomChange) { Zoom = _gameScreen.Zoom + 1 });
        };
        _zoomOutButton.Click += (_, _) =>
        {
            if (_gameScreen.Zoom > -7)
                _gameScreen.TriggerMapEvent(new MapEventArgs(MapEventType.ZoomChange) { Zoom = _gameScreen.Zoom - 1 });
        };
        SetDimensions();
        Controls = [_headerLabel, _zoomInButton, _zoomOutButton];

        _currentView =
            _gameScreen.ActiveMode.GetDefaultView(gameScreen, null, _viewHeight, _viewWidth, ForceRedraw, ViewTile);

        gameScreen.OnMapEvent += MapEventTriggered;
        player.OnUnitEvent += UnitEventTriggered;
    }

    // Button that was pressed on the map; orders are only issued when that press is released
    private MouseButton? _pressedButton;

    public override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        _pressedButton = e.Button;

        // Only a held left button can become a go-to order (and show the go-to cursor)
        if (e.Button != MouseButton.Left) return;

        var tile = GetTileAt(e.Location);
        if(tile == null) return;
        _gameScreen.ActiveMode.MouseDown(tile);
    }

    public override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == null || e.Button != _pressedButton) return;
        _pressedButton = null;

        try
        {
            _gameScreen.Focused = this;
            var tile = GetTileAt(e.Location);
            if (tile == null)
            {
                return;
            }

            if (_gameScreen.ActiveMode.MapClicked(tile, e.Button.Value))
            {
                _gameScreen.ForceRedraw();
                if (e.Button == MouseButton.Right)
                {
                    // The map centres on the tile that was right-clicked
                    _recentreTile = tile;
                }
                MapViewChange(tile);
            }
        }
        finally
        {
            _gameScreen.ActiveMode.MouseClear();
        }
    }

    private void UnitEventTriggered(object sender, UnitEventArgs e)
    {
        switch (e.EventType)
        {
            // Unit movement animation event was raised
            case UnitEventType.MoveCommand:
            {
                if (e is MovementEventArgs mo)
                {
                    _animationQueue.Enqueue(new MoveAnimation(_gameScreen, mo, _animationQueue.LastOrDefault(_currentView), _viewHeight, _viewWidth, ForceRedraw)
                    {
                        OnStart = () => _gameScreen.Sounds.Play(SoundEvents.Move)
                    });
                }

                break;
            }
            case UnitEventType.Attack:
            {
                if (e is CombatEventArgs combatEventArgs)
                {
                    AttackAnimation? attack = null;
                    attack = new AttackAnimation(_gameScreen, combatEventArgs, _animationQueue.LastOrDefault(_currentView), _viewHeight, _viewWidth, ForceRedraw)
                    {
                        OnStart = () => _gameScreen.Sounds.PlayAttack(combatEventArgs.Attacker.Type,
                            combatEventArgs.Defender.Type, attack!.Cycles)
                    };
                    _animationQueue.Enqueue(attack);
                }
                break;
            }
            case UnitEventType.MovementBlocked:
            {
                // Refused moves of our own units (no animation, so the sound plays right away)
                if (e is MovementBlockedEventArgs { Reason: BlockedReason.Zoc or BlockedReason.ZeroAttackStrength or BlockedReason.CannotAttackAirUnits })
                {
                    _gameScreen.Sounds.Play(SoundEvents.IllegalMove);
                }
                break;
            }
            case UnitEventType.NewUnitActivated:
            {
                //animType = AnimationType.Waiting;
                //if (IsActiveSquareOutsideMapView) MapViewChange(Map.ActiveXY);
                //UpdateMap();
                break;
            }
        }
    }

    public override void OnResize()
    {
        if (Bounds.Equals(_currentBounds)) return;
        _currentBounds = Bounds;
        base.OnResize();

        SetDimensions();
        //ShowTile(_selectedTile);
    }

    private void SetDimensions()
    {
        _headerLabel.Visible = !_gameScreen.ToTPanelLayout;
        _zoomInButton.Visible = !_gameScreen.ToTPanelLayout;
        _zoomOutButton.Visible = !_gameScreen.ToTPanelLayout;

        _padding = _gameScreen.ToTPanelLayout ?
            _active.GetPadding(0, false) :
            _active.GetPadding(_headerLabel.TextSize.Y, false);

        _backgroundImage?.Unload();
        _backgroundImage = ImageUtils.PaintDialogBase(_active, Width, Height, _padding, noWallpaper:true);

        if (!_gameScreen.ToTPanelLayout)
        {
            _headerLabel.Location = new(100, 0);
            _headerLabel.Width = Width - 200;
            _headerLabel.Height = _padding.Top;
            _zoomInButton.Location = new(11, 7);
            _zoomInButton.Width = _zoomInButton.GetPreferredWidth();
            _zoomInButton.Height = _zoomInButton.GetPreferredHeight();
            _zoomOutButton.Location = new(11 + _zoomInButton.Width + 2, 7);
            _zoomOutButton.Width = _zoomOutButton.GetPreferredWidth();
            _zoomOutButton.Height = _zoomOutButton.GetPreferredHeight();
        }

        _viewWidth = Width - _padding.Left - _padding.Right;
        _viewHeight = Height - _padding.Top - _padding.Bottom;
    }

    

    /// <summary>
    /// Tile at a position relative to this control (null outside the map area).
    /// </summary>
    private Tile? GetTileAt(Vector2 clickPosition)
    {
        if (clickPosition.X < _padding.Left + _padding.Right || clickPosition.X > _viewWidth + _padding.Left + _padding.Right || clickPosition.Y < _padding.Top || clickPosition.Y > _padding.Top + _viewHeight)
        {
            return null;
        }

        var map = _gameScreen.CurrentMap;
        var dim = _gameScreen.TileCache.GetDimensions(map, _gameScreen.Zoom);
        var clickedTilePosition = clickPosition - new Vector2(_padding.Left, _padding.Top) + _currentView.Offsets;
        var y = Math.DivRem((int)clickedTilePosition.Y, dim.HalfHeight, out var yRemainder);
        var odd = y % 2 == 1;
        var clickX = (int)(odd ? clickedTilePosition.X - dim.HalfWidth : clickedTilePosition.X);
        if (clickX < 0)
        {
            if (map.Flat)
            {
                clickX = 0;
            }
            else
            {
                clickX += dim.TotalWidth;
            }
        }
        else if (clickX > dim.TotalWidth)
        {
            if (map.Flat)
            {
                clickX = dim.TotalWidth - 1;
            }
            else
            {
                clickX -= dim.TotalWidth;
            }
        }

        var x = Math.DivRem(clickX, dim.TileWidth, out var xRemainder);

        if (xRemainder < dim.HalfWidth && y > 0)
        {
            if (yRemainder *  dim.HalfWidth + xRemainder *  dim.HalfHeight < dim.DiagonalCut)
            {
                y -= 1;
                if (!odd)
                {
                    x -= 1;
                    if (x < 0)
                    {
                        x = map.Flat ? 0 : map.Tile.GetLength(0) - 1;
                    }
                }
            }
        }
        else if (xRemainder > dim.HalfWidth)
        {
            if ((dim.TileWidth - xRemainder) *  dim.HalfHeight + yRemainder *  dim.HalfWidth < dim.DiagonalCut)
            {
                y -= 1;
                if (odd)
                {
                    x += 1;
                    if (x == map.Tile.GetLength(0))
                    {
                        if (map.Flat)
                        {
                            x -= 1;
                        }
                        else
                        {
                            x = 0;
                        }
                    }
                }
            }
        }

        if (0 <= y && y < map.Tile.GetLength(1))
        {
            x = Utils.WrapNumber(2 * x + _currentView.Xshift, 2 * map.XDim) / 2;
            return map.Tile[x, y];
        }

        return null;
    }

    private void MapViewChange(Tile tile)
    {
        if(_currentView.IsDefault && _currentView.Location != tile)
        {
            NextView(holdForDialogs: false);
        }
    }

    private void MapEventTriggered(object sender, MapEventArgs e)
    {
        switch (e.EventType)
        {
            case MapEventType.MinimapViewChanged:
                {
                    ForceRedraw = true;
                    if (_currentView.IsDefault)
                    {
                        if (_gameScreen.ActiveMode != _gameScreen.ViewPiece)
                        {
                            _gameScreen.ActiveMode = _gameScreen.ViewPiece;
                        }

                        if (ViewTile != _currentView.Location)
                        {
                            _recentreTile = ViewTile;
                            MapViewChange(ViewTile);
                        }
                    }

                    break;
                }
            case MapEventType.CenterOnTile:
                {
                    if (e.CenterTile == null)
                    {
                        break;
                    }

                    if (e.MoveActiveTile)
                    {
                        _gameScreen.Player.ActiveTile = e.CenterTile;
                    }
                    _centreTile = e.CenterTile;
                    _centreAnchor = _gameScreen.Player.ActiveTile;
                    ForceRedraw = true;
                    _recentreTile = e.CenterTile;
                    MapViewChange(e.CenterTile);
                    break;
                }
            case MapEventType.ZoomChange:
                {
                    _gameScreen.Zoom = e.Zoom;
                    _gameScreen.ForceRedraw();
                    _recentreTile = ViewTile;
                    NextView(holdForDialogs: false);
                }
                break;
            default: break;
        }
    }

    private Rectangle _currentBounds;

    /// <summary>
    /// When the current view started playing (raylib clock, seconds)
    /// </summary>
    private double _viewStartTime = Time.GetTime();

    public override void Draw(bool pulse)
    {
        var now = Time.GetTime();

        // The dialogs are all closed (and their handlers have run): show the active mode's view now
        if (_viewHeld && !_gameScreen.HasPendingDialogs && _currentView.IsDefault && _animationQueue.Count == 0)
        {
            _viewHeld = false;
            RefreshIdleView();
        }

        // While a dialog is open idle views stand still on their first frame (e.g. the active unit shown, not
        // blinking); they start again when it's closed
        if (_currentView.IsDefault && _animationQueue.Count == 0 && _gameScreen.IsDialogOpen)
        {
            _viewStartTime = now;
        }

        var elapsedMs = (now - _viewStartTime) * 1000;
        if (_currentView.IsDefault && _animationQueue.Count > 0)
        {
            // An idle view (static map, blinking unit) doesn't hold up a waiting move or attack
            NextView();
            elapsedMs = 0;
        }
        else if (elapsedMs >= _currentView.Duration)
        {
            var lateMs = elapsedMs - _currentView.Duration;
            NextView();

            // A slow frame shouldn't stretch a sequence of animations, so the next one starts where this one
            // ended (at most skipping it); idle views (blinking) simply start now
            if (!_currentView.IsDefault)
            {
                _viewStartTime = now - Math.Min(lateMs, _currentView.Duration) / 1000;
            }

            elapsedMs = (now - _viewStartTime) * 1000;
        }

        var paddedLoc = new Vector2(Location.X + _padding.Left, Location.Y + _padding.Top);
        DrawTerrain(paddedLoc);

        var cityDetails = new List<CityData>();

        var zoom = _gameScreen.Zoom;
        foreach (var element in _currentView.Elements)
        {
            if (element is CityData data)
            {
                element.Draw(element.Location + paddedLoc, scale: ImageUtils.ZoomScale(zoom));
                cityDetails.Add(data);  // its name is drawn after all elements
            }
            else if (element is CitySizeBox || element.IsTerrain || !_currentView.ActionTiles.Contains(element.Tile) || element.Tile.IsCityPresent)
            {
                element.Draw(element.Location + paddedLoc, isShaded: element.IsShaded, scale: ImageUtils.ZoomScale(zoom));
            }
        }

        foreach (var cityData in cityDetails)
        {
            var name = cityData.Name;
            var fontSize = 20.ZoomScale(zoom);
            var textSize = TextManager.MeasureTextEx(_active.Look.DefaultFont, name, fontSize, 1);
            var textPosition = paddedLoc + cityData.Location + new Vector2(cityData.Texture.Width.ZoomScale(zoom) / 2f , cityData.Texture.Height.ZoomScale(zoom)) - textSize /2f;

            Graphics.DrawTextEx(_active.Look.DefaultFont, name, textPosition + new Vector2(1,1), fontSize, 1, Color.Black);
            Graphics.DrawTextEx(_active.Look.DefaultFont, name, textPosition, fontSize, 1, cityData.Color.TextColour);
        }

        foreach (var animation in _currentView.GetAnimations(elapsedMs))
        {
            animation.Draw(animation.Location + paddedLoc, scale: ImageUtils.ZoomScale(zoom));
        }

        if (_backgroundImage != null)
            Graphics.DrawTextureEx(_backgroundImage.Value, Location, 0f, 1f, Color.White);

        base.Draw(pulse);
    }

    /// <summary>
    /// Terrain of the view composed at 1:1 (zoom 0), redrawn every frame
    /// </summary>
    private RenderTexture2D? _terrainTarget;

    private const int TargetSizeStep = 256;

    private static int RoundUp(int value, int step) => (value + step - 1) / step * step;

    /// <summary>
    /// Draw the terrain tiles of the current view from tile cache.
    /// Tiles are first put together at 1:1 in a render texture, where they fit exactly, and then the whole
    /// picture is scaled to the zoom. Scaling each tile on its own would leave half-transparent tile edges
    /// (gray lines between tiles) with smooth scaling.
    /// </summary>
    private void DrawTerrain(Vector2 paddedLoc)
    {
        var viewWidth = _currentView.ViewWidth;
        var viewHeight = _currentView.ViewHeight;
        var map = _currentView.Location.Map;
        var zoom = _gameScreen.Zoom;
        var scale = ImageUtils.ZoomScale(zoom);
        var dim = _gameScreen.TileCache.GetDimensions(map, zoom);
        var baseDim = _gameScreen.TileCache.GetDimensions(map, 0);

        Graphics.DrawRectangle((int)paddedLoc.X, (int)paddedLoc.Y, viewWidth, viewHeight, Color.Black);

        // Only tiles touching the view; on wrapping maps the view can also hold tiles far outside it,
        // which would push the visible ones out of the render texture
        var tiles = _currentView.Tiles.Where(t =>
            t.Location.X > -dim.TileWidth && t.Location.X < viewWidth &&
            t.Location.Y > -dim.TileHeight && t.Location.Y < viewHeight).ToList();
        if (tiles.Count == 0) return;

        // Tile positions differ by whole half tiles, so their 1:1 positions relative to the top-left tile are exact
        var minX = float.MaxValue;
        var minY = float.MaxValue;
        var maxX = float.MinValue;
        var maxY = float.MinValue;
        foreach (var tile in tiles)
        {
            minX = Math.Min(minX, tile.Location.X);
            minY = Math.Min(minY, tile.Location.Y);
            maxX = Math.Max(maxX, tile.Location.X);
            maxY = Math.Max(maxY, tile.Location.Y);
        }

        var origin = new Vector2(minX, minY);

        // Just big enough for the visible tiles; zoomed far out that is the map itself, not the view divided by zoom.
        // Rounded up so small changes (e.g. near map edges) don't recreate it.
        var usedWidth = (int)MathF.Round((maxX - origin.X) / scale) + baseDim.TileWidth;
        var usedHeight = (int)MathF.Round((maxY - origin.Y) / scale) + baseDim.TileHeight;
        var targetWidth = RoundUp(usedWidth, TargetSizeStep);
        var targetHeight = RoundUp(usedHeight, TargetSizeStep);
        if (_terrainTarget is not { } existing || existing.Texture.Width != targetWidth ||
            existing.Texture.Height != targetHeight)
        {
            _terrainTarget?.Unload();
            _terrainTarget = RenderTexture2D.Load(targetWidth, targetHeight);
        }

        var target = _terrainTarget.Value;

        Graphics.BeginTextureMode(target);
        Graphics.ClearBackground(new Color(0, 0, 0, 0));

        Texture2D? gridlines = null;
        foreach (var mapTile in tiles)
        {
            var tileDetails = _gameScreen.TileCache.GetTileDetails(mapTile.Tile, _currentView.CivilizationId);
            var dest = new Rectangle(MathF.Round((mapTile.Location.X - origin.X) / scale),
                MathF.Round((mapTile.Location.Y - origin.Y) / scale), baseDim.TileWidth, baseDim.TileHeight);
            Graphics.DrawTexturePro(tileDetails.Texture, tileDetails.Source, dest, Vector2.Zero, 0f, Color.White);

            if (mapTile.GridLabel != null)
            {
                gridlines ??= TextureCache.GetImage(_active.PicSources["gridlines"][0]);
                Graphics.DrawTexturePro(gridlines.Value, new Rectangle(0, 0, gridlines.Value.Width, gridlines.Value.Height),
                    dest, Vector2.Zero, 0f, Color.White);
            }
        }

        Graphics.EndTextureMode();

        // Scale the composed terrain to the zoom; tiles at view edges are clipped to the view area
        target.Texture.ApplyMapScaling();
        Graphics.BeginScissorMode((int)paddedLoc.X, (int)paddedLoc.Y, viewWidth, viewHeight);

        // Render textures are stored upside down, hence the negative source height
        Graphics.DrawTexturePro(target.Texture,
            new Rectangle(0, 0, targetWidth, -targetHeight),
            new Rectangle(paddedLoc.X + origin.X, paddedLoc.Y + origin.Y, targetWidth * scale, targetHeight * scale),
            Vector2.Zero, 0f, Color.White);

        // Show coords for debugging (drawn at screen size so they stay sharp)
        foreach (var mapTile in tiles)
        {
            if (mapTile.GridLabel == null) continue;
            var textSize = TextManager.MeasureTextEx(Font.GetDefault(), mapTile.GridLabel, 10, 1f);
            Graphics.DrawText(mapTile.GridLabel,
                (int)(paddedLoc.X + mapTile.Location.X + dim.TileWidth / 2f - textSize.X / 2),
                (int)(paddedLoc.Y + mapTile.Location.Y + dim.TileHeight / 2f - textSize.Y / 2), 10, Color.Yellow);
        }

        Graphics.EndScissorMode();
    }

    /// <summary>
    /// Forget the centre set by a CenterOnTile event, so the mode's view goes back to the active tile
    /// </summary>
    public void ClearCentre()
    {
        _centreTile = null;
        _centreAnchor = null;
    }

    /// <summary>
    /// Replace an idle view (static map, blinking unit) with the active mode's view now, instead of when its
    /// timer runs out. A playing move or attack isn't interrupted; the mode's view follows it as usual.
    /// </summary>
    public void RefreshIdleView()
    {
        if (!_currentView.IsDefault || _animationQueue.Count > 0) return;

        if (_gameScreen.HasPendingDialogs)
        {
            // The view changes once the dialogs are closed
            _viewHeld = true;
            return;
        }

        var view = _gameScreen.ActiveMode.GetDefaultView(_gameScreen, PreviousViewForIdleView(), _viewHeight, _viewWidth, ForceRedraw, ViewTile);
        if (ReferenceEquals(view, _currentView)) return;   // Same view (e.g. same unit blinking): keep its rhythm

        _currentView = view;
        _viewStartTime = Time.GetTime();
    }

    /// <summary>
    /// True while the map keeps its last view because dialogs are open or waiting; the active mode's view is
    /// shown once they are closed. The dialogs may change what happens next, so the view is only worked out then.
    /// </summary>
    private bool _viewHeld;

    /// <param name="holdForDialogs">Keep the last view instead of the mode's idle view while dialogs are pending
    /// (not for explicit requests such as centring or zooming)</param>
    private void NextView(bool holdForDialogs = true)
    {
        if (_animationQueue.Count > 0)
        {
            _currentView = _animationQueue.Dequeue();
        }
        else if (holdForDialogs && _gameScreen.HasPendingDialogs)
        {
            _viewHeld = true;
            if (_currentView is not StaticView)
            {
                _currentView = new StaticView(_gameScreen, _currentView, _viewHeight, _viewWidth, false,
                    _currentView.Location);
            }
        }
        else
        {
            _viewHeld = false;
            _currentView = _gameScreen.ActiveMode.GetDefaultView(_gameScreen, PreviousViewForIdleView(), _viewHeight, _viewWidth, ForceRedraw, ViewTile);
        }
        _viewStartTime = Time.GetTime();
        _currentView.OnStart?.Invoke();
    }

    private bool _forceRedraw;

    internal bool ForceRedraw
    {
        private get
        {
            var s = _forceRedraw;
            _forceRedraw = false;
            return s;
        }
        set => _forceRedraw = value;
    }
}