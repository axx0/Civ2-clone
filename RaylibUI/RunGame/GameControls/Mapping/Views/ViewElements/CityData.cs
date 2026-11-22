using System.Numerics;
using Civ2engine.MapObjects;
using Model.Core.Mapping;
using Model.ImageSets;
using Raylib_CSharp.Textures;
using RaylibUI.RunGame.GameControls.Mapping.Views.ViewElements;

namespace RaylibUI.RunGame.GameControls.Mapping;

/// <summary>
/// The city picture. It also carries the name and colour for the map's city label;
/// the size box and flag are separate elements (see <see cref="ImageUtils.GetCityElements"/>).
/// </summary>
public class CityData : TextureElement
{
    public CityData(PlayerColour color, string name, Texture2D texture, Vector2 location, Tile tile) : base(texture, location,tile)
    {
        Color = color;
        Name = name;
    }

    public string Name { get; }
    public PlayerColour Color { get; }
}
