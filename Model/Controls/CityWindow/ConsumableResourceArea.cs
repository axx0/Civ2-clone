using Raylib_CSharp.Colors;
using Raylib_CSharp.Transformations;

namespace Model.Controls;

public class ConsumableResourceArea : ResourceArea
{
    public ConsumableResourceArea(string name, Rectangle bounds, Func<int, OutputType, string> getDisplayDetails,
        bool noSurplus = false, bool labelBelow = false, Func<OutputType, Color> getColor = null, Func<OutputType, Color> getShadow = null) : base(bounds, labelBelow)
    {
        Name = name;
        GetDisplayDetails = getDisplayDetails;
        NoSurplus = noSurplus;
        GetColor = getColor ?? (_ => Color.White);
        GetShadow = getShadow ?? (_ => Color.Black);
    }

    public string Name { get; set; }
    public Func<int, OutputType, string> GetDisplayDetails { get; }
    public bool NoSurplus { get; }
    public Func<OutputType, Color> GetColor { get; }
    public Func<OutputType, Color> GetShadow { get; }
}