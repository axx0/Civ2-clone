using Model.Images;
using Raylib_CSharp.Transformations;

namespace Model.ImageSets;

public class CityImageSet
{
    public Rectangle CityRectangle { get; set; }

    /// <summary>
    /// Icon shown in the upper-left corner of a city in disorder, instead of its size box
    /// (its red is replaced with the colour of the civ). Null if the ruleset has none.
    /// </summary>
    public IImageSource? Disorder { get; set; }
    public List<CityImage[]> Sets { get; } = new();
}