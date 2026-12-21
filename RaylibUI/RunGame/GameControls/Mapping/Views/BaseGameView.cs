using System.Diagnostics;
using System.Numerics;
using System.Xml.Serialization;
using Civ2engine;
using Civ2engine.Enums;
using Civ2engine.Events;
using Civ2engine.MapObjects;
using Model;
using Model.ImageSets;
using Model.Interface;
using Raylib_CSharp.Colors;
using Raylib_CSharp.Fonts;
using Raylib_CSharp.Images;
using Raylib_CSharp.Rendering;
using Raylib_CSharp.Textures;
using Raylib_CSharp.Transformations;
using RaylibUI.RunGame.GameControls.Mapping.Views.ViewElements;
using RaylibUtils;
using ExtensionMethods;
using Model.Core.Mapping;

namespace RaylibUI.RunGame.GameControls.Mapping.Views;

public abstract class BaseGameView : IGameView
{
    private readonly GameScreen _gameScreen;
    private readonly IList<Tile> _actionTiles;

    private IList<IList<IViewElement>> _animations = new List<IList<IViewElement>>();
    
    protected readonly Vector2 ActivePos;
    protected MapDimensions Dimensions;

    /// <summary>
    /// Offset of view area from map start (in px)
    /// <0 ... view area shows whole map
    /// >0 ... a fraction of the map shown
    /// </summary>
    private Vector2 _offsets = Vector2.Zero;
    public Vector2 Offsets => _offsets;

    /// <summary>
    /// Shift of map start in x-direction (in tiles, =0 for flat)
    /// </summary>
    private int _xShift;
    public int Xshift => _xShift;

    public bool IsDefault { get; }
    public int Interval { get; }
    public IList<Tile> ActionTiles => _actionTiles;

    protected BaseGameView(GameScreen gameScreen, Tile location, IGameView? previousView, int viewHeight, int viewWidth, bool isDefault, int interval, IList<Tile> actionTiles, bool forceRedraw)
    {
        IsDefault = isDefault;
        Interval = interval;
        _gameScreen = gameScreen;
        _actionTiles = actionTiles;

        Location = location;
        ViewWidth = viewWidth;
        ViewHeight = viewHeight;

        var map = location.Map;
        Dimensions = _gameScreen.TileCache.GetDimensions(map, gameScreen.Zoom);
        
        var activeInterface = _gameScreen.Main.ActiveInterface;
        
        var cities = activeInterface.CityImages;
        var civilizationId = _gameScreen.VisibleCivId;
        CivilizationId = civilizationId;
        // Force redraw should be checked last as IsSameArea will set offsets
        if (previousView != null && IsInSameArea(previousView, location, Dimensions, forceRedraw) && !forceRedraw)
        {
            ActivePos = GetPosForTile(location);
            Tiles = previousView.Tiles;
            
            //Update elements where action just happened if any
            var previousAction = previousView.ActionTiles.Where(t=>!_actionTiles.Contains(t)).ToList();
            var newElements = new List<IViewElement>();
            foreach (var tile in previousAction)
            {
                var pos = GetPosForTile(tile);
                
                var tileDetails = _gameScreen.TileCache.GetTileDetails(tile, civilizationId);
                CalculateElementsAtTile(gameScreen, tile, newElements, activeInterface,cities,pos,tileDetails, civilizationId);
            }
            Elements = previousView.Elements.Where(e=> !previousAction.Contains(e.Tile)).Concat(newElements).ToArray();
        }
        else
        {
            var elements = new List<IViewElement>();
            var tiles = new List<MapTileDraw>();
            if (_offsets == Vector2.Zero)
            {
                CalculateOffsets(null, location, Dimensions, force: true);
            }

            var dim = _gameScreen.TileCache.GetDimensions(map, gameScreen.Zoom);
            var ypos = -_offsets.Y;

            for (var row = 0; row < map.YDim; row++)
            {
                if (ypos >= -dim.TileHeight)
                {
                    var xpos = -_offsets.X + (row % 2 * dim.HalfWidth);
                    if (!map.Flat && xpos + dim.TotalWidth < ViewWidth)
                    {
                        if (ViewWidth >= dim.TotalWidth)
                        {
                            xpos = -_offsets.X + (row % 2 * dim.HalfWidth);
                        }
                        else
                        {
                            xpos += dim.TotalWidth;
                        }
                    }

                    for (var col = _xShift / 2; col < _xShift / 2 + map.XDim; col++)
                    {
                        if (xpos >= -dim.TileWidth)
                        {
                            if (xpos >= ViewWidth)
                            {
                                if (!map.Flat)
                                {
                                    xpos -= dim.TotalWidth;
                                }
                                else
                                {
                                    break;
                                }
                            }

                            var tile = map.Tile[col % map.XDim, row];
                            if (tile == location)
                            {
                                ActivePos = new Vector2(xpos, ypos);
                            }

                            if (tile.IsExplored(civilizationId) || map.MapRevealed)
                            {
                                var tileDetails = _gameScreen.TileCache.GetTileDetails(tile, civilizationId);
                                var posVector = new Vector2(xpos, ypos);

                                // Tile is drawn every frame by MapControl; with the grid on, also show coords (for debugging)
                                var gridLabel = _gameScreen.ShowGrid
                                    ? $"({2 * col % (2 * map.XDim) + row % 2},{row})"
                                    : null;
                                tiles.Add(new MapTileDraw(tile, posVector, gridLabel));

                                CalculateElementsAtTile(gameScreen, tile, elements, activeInterface, cities, posVector, tileDetails, civilizationId);
                            }
                        }

                        xpos += dim.TileWidth;
                    }
                }

                ypos += dim.HalfHeight;
                if (ypos > ViewHeight)
                {
                    break;
                }
            }

            Tiles = tiles;
            Elements = elements.ToArray();

            gameScreen.TriggerMapEvent(new MapEventArgs(MapEventType.MapViewChanged)
            {
                MapStartXy = [Utils.WrapNumber(Math.Max(0, (int)_offsets.X / dim.HalfWidth) + _xShift, 2 * map.XDim), 
                    (int)_offsets.Y / dim.HalfHeight],
                MapDrawSq = [ViewWidth / dim.HalfWidth, ViewHeight / dim.HalfHeight],
                Xshift = _xShift
            });
        }
    }


    private void CalculateElementsAtTile(GameScreen gameScreen, Tile tile, List<IViewElement> elements,
        IUserInterface activeInterface,
        CityImageSet cities,
        Vector2 posVector, TileDetails tileDetails, int civilizationId)
    {
        PlayerTile? playerKnowledge;
        if (tile.Map.MapRevealed)
        {
            // Whole map shown: the tile as it really is
            playerKnowledge = new PlayerTile(tile);
        }
        else if (tile.PlayerKnowledge == null || tile.PlayerKnowledge.Length <= civilizationId ||
                 tile.PlayerKnowledge[civilizationId] == null)
        {
            return; //We know nothing of this tile 
        }
        else
        {
            playerKnowledge = tile.PlayerKnowledge[civilizationId];
        }

        if (playerKnowledge.CityHere != null)
        {
            // The city as the player knows it (owner and size may be out of date)
            var knownCity = playerKnowledge.CityHere;
            var apparentOwner = _gameScreen.Game.Players[knownCity.OwnerId].Civilization;
            var cityImage = ImageUtils.GetCityImage(activeInterface, apparentOwner, tile.CityHere, knownCity.Size);
            var cityPos = posVector with{ Y = posVector.Y + Dimensions.TileHeight - TextureCache.GetImage(cityImage.Image).Height.ZoomScale(gameScreen.Zoom) };

            // The flag shows if units were in the city when the civ last saw it; it is kept up to date while the
            // tile is seen, and stays as it was after that until the civ sees the tile again
            if (tile.Map.MapRevealed || tile.Map.IsCurrentlyVisible(tile, civilizationId))
            {
                knownCity.Occupied = tile.UnitsHere.Count > 0;
                knownCity.Disorder = tile.CityHere?.CivilDisorder ?? knownCity.Disorder;
            }

            ImageUtils.GetCityElements(activeInterface, cityImage, knownCity.OwnerId, knownCity.Name, knownCity.Size,
                tile, cityPos, elements, showFlag: knownCity.Occupied, disorder: knownCity.Disorder);
        }
        else if ((tile.Map.MapRevealed || tile.Map.IsCurrentlyVisible(tile, civilizationId)) && tile.UnitsHere.Count > 0)
        {
            var unit = tile.GetTopUnit();

            if (tileDetails.ForegroundElement is UnitHidingImprovement unitImp)
            {
                if (unitImp.UnitDomain == unit.Domain)
                {
                    var impImage = ImageUtils.GetImpImage(activeInterface, unitImp.UnitImage,
                        tile.Owner);
                    elements.Add(new TextureElement(
                        texture: impImage, location: posVector with { Y = posVector.Y + Dimensions.TileHeight - impImage.Height.ZoomScale(gameScreen.Zoom) }, tile: tile, isTerrain: true));
                }
                else
                {
                    var impImage = ImageUtils.GetImpImage(activeInterface, unitImp.Image,
                        tile.Owner);
                    elements.Add(new TextureElement(
                        texture: impImage,
                        location: posVector with { Y = posVector.Y + Dimensions.TileHeight - impImage.Height.ZoomScale(gameScreen.Zoom) },
                        tile: tile, isTerrain: true));

                    
                    ImageUtils.GetUnitTextures(unit, activeInterface, gameScreen.Game, elements,
                        posVector with
                        {
                            Y = posVector.Y + Dimensions.TileHeight -
                                activeInterface.UnitImages.UnitRectangle.Height.ZoomScale(gameScreen.Zoom)
                        });
                }
            }
            else
            {
                ImageUtils.GetUnitTextures(unit, activeInterface, gameScreen.Game, elements,
                    posVector with
                    {
                        Y = posVector.Y + Dimensions.TileHeight -
                            activeInterface.UnitImages.UnitRectangle.Height.ZoomScale(gameScreen.Zoom)
                    });
                if (tileDetails.ForegroundElement != null)
                {
                    var impImage = ImageUtils.GetImpImage(activeInterface,
                        tileDetails.ForegroundElement.Image, tile.Owner);
                    elements.Add(new TextureElement(
                        texture: impImage,
                        location: posVector with{ Y = posVector.Y + Dimensions.TileHeight - impImage.Height.ZoomScale(gameScreen.Zoom)
                        }, tile: tile, isTerrain: true));
                }
            }
        }
        else if (tileDetails.ForegroundElement != null)
        {
            var impImage = ImageUtils.GetImpImage(activeInterface,
                tileDetails.ForegroundElement.Image, tile.Owner);
            elements.Add(new TextureElement(
                texture: impImage,
                location: posVector with { Y = posVector.Y + Dimensions.TileHeight - impImage.Height.ZoomScale(gameScreen.Zoom) },
                tile: tile, isTerrain: true));
        }
    }

    protected Vector2 GetPosForTile(Tile tile)
    {
        return new Vector2(Utils.WrapNumber(tile.XIndex - _xShift / 2, Location.Map.XDim) * Dimensions.TileWidth + tile.Odd * Dimensions.HalfWidth,
                   tile.Y * Dimensions.HalfHeight) - _offsets;
    }

    public IReadOnlyList<MapTileDraw> Tiles { get; }

    public int CivilizationId { get; }

    private bool IsInSameArea(IGameView previousView, Tile location, MapDimensions dimensions, bool force = false)
    {
        if (previousView.Location.Map != location.Map) return false;
        if (previousView.ViewHeight != ViewHeight || previousView.ViewWidth != ViewWidth) return false;

        // A forced redraw rebuilds the tiles but keeps the scroll position while the tile is in view.
        // Centring on a tile is asked for by building the view without a previous view.
        return !CalculateOffsets(previousView, location, dimensions, force: false);
    }

    private bool CalculateOffsets(IGameView? previousView, Tile location, MapDimensions dimensions, bool force = false)
    {
        if (previousView != null)
        {
            _offsets = previousView.Offsets;
            _xShift = previousView.Xshift;
        }
        bool setOffsetX, setOffsetY;
        int offsetX, offsetY, xShift;

        // Whole map in y-dir shown
        if (ViewHeight >= dimensions.TotalHeight)
        {
            offsetY = (dimensions.TotalHeight - ViewHeight) /2;
            setOffsetY = offsetY != (int)_offsets.Y;
        }
        // Part of map in y-dir shown
        else
        {
            // Get candidates for new offsets
            var tileTop = location.Y * dimensions.HalfHeight;    // map start to active tile
            offsetY = tileTop + dimensions.HalfHeight - ViewHeight / 2;  // center active tile on screen
            offsetY = (int)(Math.Round((double)offsetY / dimensions.HalfHeight, 0) * dimensions.HalfHeight);  // round offset to a half tile value

            var currentOffsetYPos = tileTop - _offsets.Y;   // Distance between active tile and start of view area in y-dir

            // Set offset if active tile is beyond view area
            setOffsetY = currentOffsetYPos < 0 || currentOffsetYPos + dimensions.TileHeight > ViewHeight;

            // Limit view to edges of map (if active tile is beyond view or when starting game or when moving with mouse)
            if (offsetY < 0)
            {
                offsetY = 0;
                setOffsetY = offsetY != (int)_offsets.Y;
            }
            else if (offsetY + ViewHeight > dimensions.TotalHeight)
            {
                offsetY = dimensions.TotalHeight - ViewHeight;
                setOffsetY = offsetY != (int)_offsets.Y;
            }
        }

        xShift = location.Map.Flat ? 0 : Utils.WrapNumber(location.X - 2 * location.Map.XDim / 2, 2 * location.Map.XDim);
        if (previousView == null)
        {
            _xShift = xShift;
        }

        // Whole map in x-dir shown
        if (ViewWidth >= dimensions.TotalWidth)
        {
            offsetX = (dimensions.TotalWidth - ViewWidth) /2;
            setOffsetX = offsetX != (int)_offsets.X;
        }
        // Part of map in x-dir shown
        else
        {
            // Get candidates for new offsets
            var tileLeft = Utils.WrapNumber(location.X - _xShift, 2 * location.Map.XDim) * dimensions.HalfWidth;    // map start to active tile
            offsetX = tileLeft + dimensions.HalfWidth - ViewWidth / 2;  // center active tile on screen
            offsetX = (int)(Math.Round((double)offsetX / dimensions.HalfWidth, 0) * dimensions.HalfWidth);  // round offset to a half tile value

            var currentOffsetXPos = tileLeft - _offsets.X;  // Distance between active tile and start of view area in x-dir
            setOffsetX = currentOffsetXPos < 0 || currentOffsetXPos + dimensions.TileWidth > ViewWidth;   // Active tile is beyond view area

            if (location.Map.Flat)
            {
                if (offsetX < 0)
                {
                    offsetX = 0;
                    setOffsetX = offsetX != (int)_offsets.X;
                }
                else if (offsetX + ViewWidth > dimensions.TotalWidth)
                {
                    offsetX = dimensions.TotalWidth - ViewWidth;
                    setOffsetX = offsetX != (int)_offsets.X;
                }
            }
            else
            {
                if (setOffsetY || setOffsetX || force)
                {
                    // Recalculate offset with new xShift
                    tileLeft = Utils.WrapNumber(location.X - xShift, 2 * location.Map.XDim) * dimensions.HalfWidth;    // map start to active tile
                    offsetX = tileLeft + dimensions.HalfWidth - ViewWidth / 2;  // center active tile on screen
                    offsetX = (int)(Math.Round((double)offsetX / dimensions.HalfWidth, 0) * dimensions.HalfWidth);  // round offset to a half tile value
                    setOffsetX = true;
                }
            }
        }

        if (force || setOffsetX || setOffsetY)
        {
            _offsets.X = offsetX;
            _offsets.Y = offsetY;
            _xShift = xShift;
        }

        return setOffsetX || setOffsetY;
    }

    public Tile Location { get; }

    public IViewElement[] Elements { get; }
    public int ViewHeight { get; }
    public int ViewWidth { get; set; }

    /// <summary>
    /// Frames set with <see cref="SetAnimation"/> are each shown for <see cref="Interval"/> ms
    /// </summary>
    public virtual double Duration => Interval * Math.Max(1, _animations.Count);

    public Action? OnStart { get; init; }

    /// <summary>
    /// The frame for this time; frames are picked by time, so the speed doesn't depend on the frame rate
    /// </summary>
    public virtual IEnumerable<IViewElement> GetAnimations(double elapsedMs)
    {
        if (_animations.Count == 0) return [];
        var frame = Math.Clamp((int)(elapsedMs / Interval), 0, _animations.Count - 1);
        return _animations[frame];
    }

    protected void SetAnimation(IList<IViewElement> frameSet)
    {
        _animations.Add(frameSet);
    }
}