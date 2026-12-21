using System.Numerics;
using Model;
using Model.Controls;
using Model.Core;
using Raylib_CSharp.Textures;
using RaylibUI.RunGame.GameControls.Mapping;
using RaylibUI.RunGame.GameControls.Mapping.Views.ViewElements;

namespace RaylibUI;

/// <summary>
/// Turns a list of <see cref="DialogImage"/>s into the pieces to draw and works out the size of the whole picture.
/// Units and cities are built by the same code as on the map (<see cref="ImageUtils.GetUnitTextures"/>,
/// <see cref="ImageUtils.GetCityElements"/>).
/// </summary>
public sealed class DialogImageLayout
{
    private readonly List<(IViewElement Piece, DialogImage Image)> _pieces = [];
    private float _minX, _minY, _maxX, _maxY;
    private bool _empty = true;

    /// <summary>
    /// Size of the whole picture, in pixels.
    /// </summary>
    public int Width => _empty ? 0 : (int)Math.Ceiling(_maxX - _minX);
    public int Height => _empty ? 0 : (int)Math.Ceiling(_maxY - _minY);

    /// <param name="currentCivId">The local player's civ (default shield colour of unit types).</param>
    /// <param name="game">For a unit's order letter (without it the letter is "-").</param>
    public DialogImageLayout(IEnumerable<DialogImage> images, IUserInterface active, int currentCivId, IGame? game = null)
    {
        foreach (var image in images)
        {
            var pieces = new List<IViewElement>();
            switch (image)
            {
                case DialogPicture picture:
                    var pictureSource = active.PicSources[picture.Key][picture.Index];
                    var pictureTexture = picture.RecolourCivId is { } recolourCiv
                        ? TextureCache.GetRecoloured(pictureSource, active, recolourCiv)
                        : TextureCache.GetImage(pictureSource);
                    pieces.Add(new TextureElement(pictureTexture, Vector2.Zero, null!));
                    break;
                case DialogSourceImage source:
                    pieces.Add(new TextureElement(TextureCache.GetImage(source.Source), Vector2.Zero, null!));
                    break;
                case DialogUnit unit:
                    // Extras left null are taken from the unit
                    ImageUtils.GetUnitTextures(unit.Unit, active, game, pieces, Vector2.Zero, options: new UnitDrawOptions
                    {
                        ShowShield = unit.ShowShield, ShowHealthBar = unit.ShowHealthBar,
                        HitPoints = unit.HitPoints, ShieldCivId = unit.ShieldCivId,
                        ShowOrder = unit.ShowOrder, OrderText = unit.OrderText,
                        Stacked = unit.Stacked, Fortified = unit.Fortified, Sleeping = unit.Sleeping
                    });
                    break;
                case DialogUnitType unitType:
                    ImageUtils.GetUnitTypeTextures(unitType.Definition, unitType.ShieldCivId ?? currentCivId, active, pieces, Vector2.Zero,
                        new UnitDrawOptions
                        {
                            ShowShield = unitType.ShowShield, ShowHealthBar = unitType.ShowHealthBar,
                            HitPoints = unitType.HitPoints,
                            ShowOrder = unitType.ShowOrder, OrderText = unitType.OrderText,
                            Stacked = unitType.Stacked, Fortified = unitType.Fortified, Sleeping = unitType.Sleeping
                        });
                    break;
                case DialogCity dialogCity:
                    var city = dialogCity.City;
                    ImageUtils.GetCityElements(active, ImageUtils.GetCityImage(active, city.Owner, city, city.Size),
                        city.OwnerId, city.Name, city.Size, city.Location, Vector2.Zero, pieces,
                        showFlag: dialogCity.ShowFlag, showSize: dialogCity.ShowSize, disorder: city.CivilDisorder);
                    break;
            }

            foreach (var piece in pieces)
            {
                Extend(piece, image);
                _pieces.Add((piece, image));
            }
        }
    }

    /// <summary>
    /// Draw the picture with its top-left corner here.
    /// </summary>
    public void Draw(Vector2 topLeft)
    {
        var origin = topLeft - new Vector2(_minX, _minY);
        foreach (var (piece, image) in _pieces)
        {
            piece.Draw(origin + image.Offset + piece.Location, image.Scale, piece.IsShaded);
        }
    }

    /// <summary>
    /// Grow the picture's outline by a piece. Health bars and order letters lie on the shield, so only
    /// textures and size boxes count.
    /// </summary>
    private void Extend(IViewElement piece, DialogImage image)
    {
        var scale = image.Scale;
        switch (piece)
        {
            case TextureElement texture:
                var at = image.Offset + piece.Location + texture.Offset * scale;
                Extend(at.X, at.Y, texture.Texture.Width * scale, texture.Texture.Height * scale);
                break;
            case CitySizeBox box:
                var boxAt = image.Offset + piece.Location + new Vector2((int)(box.Offset.X * scale), (int)(box.Offset.Y * scale));
                var size = box.Measure(scale);
                Extend(boxAt.X - 1, boxAt.Y, size.X + 2, size.Y);    // the outline is 1 px wider on each side
                break;
        }
    }

    private void Extend(float x, float y, float width, float height)
    {
        if (_empty)
        {
            (_minX, _minY, _maxX, _maxY) = (x, y, x + width, y + height);
            _empty = false;
            return;
        }
        _minX = Math.Min(_minX, x);
        _minY = Math.Min(_minY, y);
        _maxX = Math.Max(_maxX, x + width);
        _maxY = Math.Max(_maxY, y + height);
    }
}
