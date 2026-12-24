using Civ2engine;
using Civ2engine.Enums;
using Civ2engine.MapObjects;
using Model;
using Model.Controls;
using Model.Core;
using Raylib_CSharp.Colors;
using Raylib_CSharp.Fonts;
using Raylib_CSharp.Images;
using Raylib_CSharp.Rendering;
using Raylib_CSharp.Textures;
using Raylib_CSharp.Transformations;
using RaylibUI.RunGame.GameControls.Mapping;
using RaylibUtils;
using System.Numerics;
using Model.Core.Mapping;

namespace RaylibUI.RunGame.GameControls.CityControls;

public class CityTileMap : BaseControl
{
    private readonly CityWindow _cityWindow;
    private IList<CityMapSprite> _sprites = new List<CityMapSprite>();
    private Vector2 _mapSize;
    private List<CityMapSprite> _resourceSprites = [];

    /// <summary>Tiles the city owner hasn't explored, drawn black (map-space, before scaling)</summary>
    private List<Rectangle> _unexploredTiles = [];
    private float _scaleFactor;
    private Vector2 _offset;
    private readonly string _text;
    private readonly IUserInterface _active;
    private int _organizationLevel;
    private readonly CityLabel _label;
    private readonly CityWindowLayout _props;
    // Tile sizes the map was drawn with (set in Redraw); clicks must use the same ones
    private MapDimensions? _dim;

    private IList<IViewElement> _viewElements;

    public CityTileMap(CityWindow cityWindow, IGame game) : base(cityWindow)
    {
        _cityWindow = cityWindow;
        _active = cityWindow.MainWindow.ActiveInterface;
        _props = _cityWindow.CityWindowProps;
        Click += OnClick;
        _label = new CityLabel(_cityWindow, _props.Labels["ResourceMap"]);
        Controls.Add(_label);
        _organizationLevel = cityWindow.City.GetOrganizationLevel(game.Rules);
        // Builds, sales and cheats change what the tiles produce, so redraw the resource icons at once
        _cityWindow.ResourceProductionChanged += (_, _) => Redraw();
    }

    private void OnClick(object? sender, MouseEventArgs e)
    {
        var originalClickPos = e.Location;
        var removeOffset = originalClickPos - _offset;
        var restoreScale = removeOffset / _scaleFactor;
        
        var city = _cityWindow.City;
        var gameScreen = _cityWindow.CurrentGameScreen;

        if (_dim is not { } dim)
        {
            return;
        }

        var zeroY = city.Location.Y - 3;
        var (ydim, yrem )= Math.DivRem((int)restoreScale.Y, dim.HalfHeight);
        var y = zeroY + ydim;
        
        var odd = y % 2 == city.Location.Odd;

        if (odd)
        {
            restoreScale.X -= dim.HalfWidth;
        }


        var zeroX = city.Location.XIndex - 1;

        var (xdim, xrem )= Math.DivRem((int)restoreScale.X, dim.TileWidth);
        var x = zeroX + xdim;
        
        if (x < 0)
        {
            if (city.Location.Map.Flat)
            {
                x = 0;
            }
            else
            {
                x += dim.TotalWidth;
            }
        }
        else if (x > dim.TotalWidth)
        {
            if (city.Location.Map.Flat)
            {
                x = dim.TotalWidth - 1;
            }
            else
            {
                x -= dim.TotalWidth;
            }
        }

        if (xrem < dim.HalfWidth && y > 0)
        {
            if (yrem *  dim.HalfWidth + xrem *  dim.HalfHeight < dim.DiagonalCut)
            {
                y -= 1;
                if (!odd)
                {
                    x -= 1;
                    if (x < 0)
                    {
                        x = city.Location.Map.Flat ? 0 : city.Location.Map.Tile.GetLength(0) - 1;
                    }
                }
            }
        }
        else if (xrem > dim.HalfWidth)
        {
            if ((dim.TileWidth - xrem) *  dim.HalfHeight + yrem *  dim.HalfWidth < dim.DiagonalCut)
            {
                y -= 1;
                if (odd)
                {
                    x += 1;
                    if (x == city.Location.Map.Tile.GetLength(0))
                    {
                        if (city.Location.Map.Flat)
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

        if (city.Location.Odd == 0 && y % 2 == 1)
        {
            //I don't know why this adjustment is needed, there's probably a bug earlier in the function
            x -= 1;
        }

        //If we don't have a valid tile return 
        if (0 > y || y >= city.Location.Map.Tile.GetLength(1)) return;
        
        var tile = city.Location.Map.Tile[x, y];
        // if the tile is outside the city radius do nothing
        if (!city.Location.CityRadius().Contains(tile)) return;

        // unexplored tiles can't be worked
        if (!tile.IsExplored(city.OwnerId)) return;

        // if there are foreign units here can't use this square
        if (tile.UnitsHere.Any(u => u.Owner != city.Owner))
        {
            // play bad action sound??
            return;
        }
        if (tile.CityHere != null)
        {
            if (tile.CityHere != city)
            {
                //play bad action sound?
                return;
            }

            foreach (var wt in city.WorkedTiles.ToArray())
            {
                wt.WorkedBy = null;
            }
            city.AutoAddDistributionWorkers(gameScreen.Game.Rules);
                    
        }
        else if (tile.WorkedBy != null)
        {
            if (tile.WorkedBy != city)
            {
                //Play bad action sound?
                return;
            }
            tile.WorkedBy = null;
        }
        else
        {
            // if equal we still allow since worked tiles include the city centre
            if (city.WorkedTiles.Count > city.Size)
            {
                // Play bad action?
                return;
            }
            tile.WorkedBy = city;
        }

        _cityWindow.UpdateProduction();
        Redraw();
    }

    public override void Draw(bool pulse)
    {
        var adjustedLocation = new Vector2(Parent.Bounds.X, Parent.Bounds.Y) + Location + _offset;

        // Put the 4x4 tile area together at 1:1 (tiles fit exactly), then scale the whole picture to the control.
        // Scaling each tile on its own would leave half-transparent tile edges (gray lines) with smooth scaling.
        var targetWidth = (int)_mapSize.X;
        var targetHeight = (int)_mapSize.Y;
        if (_target is not { } existing || existing.Texture.Width != targetWidth ||
            existing.Texture.Height != targetHeight)
        {
            _target?.Unload();
            _target = RenderTexture2D.Load(targetWidth, targetHeight);
        }

        var target = _target.Value;
        Graphics.BeginTextureMode(target);
        Graphics.ClearBackground(new Color(0, 0, 0, 0));
        var tileCache = _cityWindow.CurrentGameScreen.CityTileCache;
        foreach (var tile in _unexploredTiles)
        {
            // Diamond of the tile (both winding orders, so it shows whichever way the triangle faces)
            var top = new Vector2(tile.X + tile.Width / 2, tile.Y);
            var left = new Vector2(tile.X, tile.Y + tile.Height / 2);
            var bottom = new Vector2(tile.X + tile.Width / 2, tile.Y + tile.Height);
            var right = new Vector2(tile.X + tile.Width, tile.Y + tile.Height / 2);
            Graphics.DrawTriangle(top, left, bottom, Color.Black);
            Graphics.DrawTriangle(top, bottom, left, Color.Black);
            Graphics.DrawTriangle(top, bottom, right, Color.Black);
            Graphics.DrawTriangle(top, right, bottom, Color.Black);
        }

        foreach (var sprite in _sprites)
        {
            if (sprite.Terrain != null)
            {
                var tileDetails = tileCache.GetTileDetails(sprite.Terrain, _cityWindow.City.Owner.Id);
                Graphics.DrawTexturePro(tileDetails.Texture, tileDetails.Source, sprite.Dest, Vector2.Zero, 0f, sprite.Tint);
            }
            else
            {
                Graphics.DrawTexturePro(sprite.Texture, sprite.Source, sprite.Dest, Vector2.Zero, 0f, sprite.Tint);
            }
        }
        Graphics.EndTextureMode();

        target.Texture.ApplyMapScaling();
        // Render textures are stored upside down, hence the negative source height
        Graphics.DrawTexturePro(target.Texture, new Rectangle(0, 0, targetWidth, -targetHeight),
            new Rectangle(adjustedLocation.X, adjustedLocation.Y, targetWidth * _scaleFactor, targetHeight * _scaleFactor),
            Vector2.Zero, 0f, Color.White);

        // Resource icons are drawn on top of the scaled map, at the same scale as the map
        foreach (var icon in _resourceSprites)
        {
            // Snap to whole pixels so icons stay on the pixel grid (no sub-pixel sampling)
            var dest = new Rectangle(MathF.Round(icon.Dest.X * _scaleFactor + adjustedLocation.X),
                MathF.Round(icon.Dest.Y * _scaleFactor + adjustedLocation.Y),
                MathF.Round(icon.Dest.Width * _scaleFactor), MathF.Round(icon.Dest.Height * _scaleFactor));
            Graphics.DrawTexturePro(icon.Texture, icon.Source, dest, Vector2.Zero, 0f, icon.Tint);
        }

        foreach (var element in _viewElements)
        {
            element.Draw(element.Location * _scaleFactor + adjustedLocation, _scaleFactor);
        }

        _label.Draw(true);
    }

    public override void OnResize()
    {
        _cityWindow.Place(this, _cityWindow.CityWindowProps.TileMap);
        base.OnResize();
        _label.OnResize();
        Redraw();
    }

    /// <summary>
    /// Shared by all city windows (one is drawn at a time); composed again every frame, so it never goes stale
    /// and isn't left behind when a city window closes
    /// </summary>
    private static RenderTexture2D? _target;

    private void Redraw()
    {
        var city = _cityWindow.City;
        var gameScreen = _cityWindow.CurrentGameScreen;

        var cities = gameScreen.Main.ActiveInterface.CityImages;
        var unitsSet = gameScreen.Main.ActiveInterface.UnitImages;
        var tileCache = gameScreen.TileCache;

        // The terrain shown here is the owner's knowledge; start from a fresh cache so it can't be out of date
        gameScreen.CityTileCache.Clear();

        Map map = city.Location.Map;
        // Composed at zoom -2 (as the original game draws the map), then scaled to fit the control
        var dim = tileCache.GetDimensions(map, -2);
        _dim = dim;
        var width = dim.TileWidth * 4;
        var height = dim.TileHeight * 4;
        var xcentre = width / 2 - dim.HalfWidth;
        var ycentre = height / 2 - dim.HalfHeight;

        var sprites = new List<CityMapSprite>();
        var viewPiece = TextureCache.GetImage(gameScreen.Main.ActiveInterface.MapImages.ViewPiece, _active);

        var elements = new List<IViewElement>();
        var cityData = new List<CityMapSprite>();
        // The city owner's knowledge, whoever is looking and whatever the map view is
        var activeCiv = city.Owner;
        var unexploredTiles = new List<Rectangle>();
        foreach (var tile in city.Location.CityRadius())
        {
            if (!tile.IsExplored(activeCiv.Id))
            {
                unexploredTiles.Add(new Rectangle(xcentre + (tile.X - city.Location.X) * dim.HalfWidth,
                    ycentre + (tile.Y - city.Location.Y) * dim.HalfHeight, dim.TileWidth, dim.TileHeight));
            }
            else
            {
                var locationX = xcentre + (tile.X - city.Location.X) * dim.HalfWidth;
                var locationY = ycentre + (tile.Y - city.Location.Y) * dim.HalfHeight;
                var dstRec = new Rectangle(locationX,
                    locationY, dim.TileWidth, dim.TileHeight);

                // Terrain is looked up in the tile cache when drawn (its atlas slot changes if the tile is redrawn)
                sprites.Add(new CityMapSprite(default, default, dstRec, Color.White, tile));
                if (tile.CityHere != null)
                {
                    var cityStyleIndex = tile.CityHere.Owner.CityStyle;
                    if (tile.CityHere.Owner.Epoch == (int)EpochType.Industrial)
                    {
                        cityStyleIndex = 4;
                    }
                    else if (tile.CityHere.Owner.Epoch == (int)EpochType.Modern)
                    {
                        cityStyleIndex = 5;
                    }
                    var sizeIncrement =
                        gameScreen.Main.ActiveInterface.GetCityIndexForStyle(cityStyleIndex,
                            tile.CityHere, tile.CityHere.Size);
                    cityData.Add(new CityMapSprite(
                        TextureCache.GetImage(cities.Sets[cityStyleIndex][sizeIncrement].Image, _active),
                        cities.CityRectangle, dstRec, Color.White));
                }
                else if (tile.UnitsHere.Any(u => u.Owner != city.Owner))
                {
                    ImageUtils.GetUnitTextures(tile.GetTopUnit(), _active, _cityWindow.CurrentGameScreen.Game, elements,
                        new Vector2(locationX, locationY - (int)unitsSet.UnitRectangle.Height + dim.TileHeight), true);
                    // units.Add(new Element()
                    // {
                    //     Image = ImageUtils.GetUnitImage(gameScreen.Main.ActiveInterface, tile.GetTopUnit()),
                    //     X = locationX,
                    //     Y = locationY - (int)unitsSet.UnitRectangle.Height + dim.TileHeight
                    // });
                }

                if (tile.WorkedBy != null && tile.WorkedBy != city)
                {
                    sprites.Add(new CityMapSprite(viewPiece, MapImage.TileRec, dstRec, Color.Red));
                }
            }
        }

        //Cities must be drawn after terrain since they sometimes overdraw onto later tiles
        sprites.AddRange(cityData);

        var resources =
            gameScreen.Main.ActiveInterface.ResourceImages.ToDictionary(k => k.Name,
                v => TextureCache.GetImage(v.SmallImage, _active));

        _organizationLevel = city.GetOrganizationLevel(gameScreen.Game.Rules);
        var lowOrganisation = _organizationLevel == 0;
        var resourceSprites = new List<CityMapSprite>();
        var resourceXOffset = 10;
        var resourceWidth = resources.First().Value.Width;
        var resourceHeight = resources.First().Value.Height;
        var resourceYOffset = dim.HalfHeight - resourceHeight / 2;
        var resourceRect = new Rectangle(0, 0, resourceWidth, resourceHeight);
        // Gap between resource icons, in pixels at 1:1. Two icons use icon width + 1, then the gap drops for each
        // extra icon, down to 1 from nine icons on.
        static int IconSpacing(int icons, int iconWidth)
        {
            int[] drops = [0, 1, 4, 6, 7, 8, 9];
            var index = icons - 2;
            if (index < 0) return iconWidth + 1;
            if (index >= drops.Length) return 1;
            return Math.Max(1, iconWidth + 1 - drops[index]);
        }

        foreach (var workedTile in city.WorkedTiles)
        {
            var food = workedTile.GetFood(lowOrganisation);
            var shields = workedTile.GetShields(lowOrganisation);
            var trade = workedTile.GetTrade(_organizationLevel);

            var totalResources = food + shields + trade;
            if (totalResources > 0)
            {
                var locationX = xcentre + (workedTile.X - city.Location.X) * dim.HalfWidth + resourceXOffset;
                var locationY = ycentre + (workedTile.Y - city.Location.Y) * dim.HalfHeight + resourceYOffset;
                var spacing = IconSpacing(totalResources, resourceWidth);
                var destRect = resourceRect with { X = locationX, Y = locationY };
                for (var i = 0; i < food; i++)
                {
                    resourceSprites.Add(new CityMapSprite(resources["Food"], resourceRect, destRect, Color.White));
                    destRect.X += spacing;
                }
                for (var i = 0; i < shields; i++)
                {
                    resourceSprites.Add(new CityMapSprite(resources["Shields"], resourceRect, destRect, Color.White));
                    destRect.X += spacing;
                }
                for (var i = 0; i < trade; i++)
                {
                    resourceSprites.Add(new CityMapSprite(resources["Trade"], resourceRect, destRect, Color.White));
                    destRect.X += spacing;
                }
            }
        }

        _sprites = sprites;
        _unexploredTiles = unexploredTiles;
        _viewElements = elements;
        _resourceSprites = resourceSprites;

        _mapSize = new Vector2(width, height);
        _scaleFactor = Width / (float)width;

        _offset = new Vector2(0, (Height - height * _scaleFactor) / 2f);
    }
}

/// <summary>
/// One texture drawn on the city tile map, in map-space coordinates (before scaling to the control).
/// With <paramref name="Terrain"/> set, the tile's terrain from the tile cache is drawn instead of Texture/Source.
/// </summary>
public readonly record struct CityMapSprite(Texture2D Texture, Rectangle Source, Rectangle Dest, Color Tint,
    Tile? Terrain = null);