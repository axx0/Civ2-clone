using Civ2engine;
using Model.Core.Cities;
using Model.Images;
using Raylib_CSharp.Colors;

namespace Model.Controls;

public class ResourceInfo
{
    public string Name { get; set; }
    public Func<int, City, string> GetResourceLabel { get; set; }
    public IImageSource Icon { get; set; }
    public Color Tint { get; set; } = Color.White;
}