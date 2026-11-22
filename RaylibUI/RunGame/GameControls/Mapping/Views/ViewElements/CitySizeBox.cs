using System.Numerics;
using Model.Core.Mapping;
using Model.Interface;
using Raylib_CSharp.Colors;
using Raylib_CSharp.Fonts;
using Raylib_CSharp.Rendering;

namespace RaylibUI.RunGame.GameControls.Mapping;

/// <summary>
/// The box with the city's size, in the owner's colour, at the city picture's size location.
/// </summary>
public class CitySizeBox : IViewElement
{
    private const int FontSize = 14;
    private readonly string _text;
    private readonly Color _colour;

    public CitySizeBox(int size, Color colour, Vector2 location, Tile tile, Vector2 offset)
    {
        _text = size.ToString();
        _colour = colour;
        Location = location;
        Tile = tile;
        Offset = offset;
    }

    /// <summary>
    /// Position in the city picture (unscaled)
    /// </summary>
    public Vector2 Offset { get; }

    public Vector2 Location { get; set; }
    public Tile Tile { get; set; }
    public bool IsTerrain => false;
    public bool IsShaded => false;

    /// <summary>
    /// Size of the box at this scale (the outline is 1 px wider on each side).
    /// </summary>
    public Vector2 Measure(float scale) => TextManager.MeasureTextEx(Fonts.TnRbold, _text, (int)(FontSize * scale), 0);

    public void Draw(Vector2 adjustedLocation, float scale = 1f, bool isShaded = false)
    {
        // Whole pixels, so the box sits exactly where it did before it was a view element
        var pos = adjustedLocation + new Vector2((int)(Offset.X * scale), (int)(Offset.Y * scale));
        var fontSize = (int)(FontSize * scale);
        var textSize = TextManager.MeasureTextEx(Fonts.TnRbold, _text, fontSize, 0);

        Graphics.DrawRectangle((int)pos.X, (int)pos.Y, (int)textSize.X, (int)textSize.Y, _colour);
        Graphics.DrawRectangleLines((int)pos.X - 1, (int)pos.Y, (int)textSize.X + 2, (int)textSize.Y, Color.Black);
        Graphics.DrawTextEx(Fonts.TnRbold, _text, pos, fontSize, 0, Color.Black);
    }

    public IViewElement CloneForLocation(Vector2 newLocation)
    {
        return new CitySizeBox(int.Parse(_text), _colour, newLocation, Tile, Offset);
    }
}
