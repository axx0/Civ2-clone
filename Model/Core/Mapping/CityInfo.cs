namespace Model.Core.Mapping;

public class CityInfo
{
    public string Name { get; set; }
    public int Size { get; set; }
    public int OwnerId { get; set; }

    /// <summary>Whether the city had units in it when the civ last saw it (decides if its flag is shown)</summary>
    public bool Occupied { get; set; }

    /// <summary>Whether the city was in civil disorder when the civ last saw it (shown instead of the size box)</summary>
    public bool Disorder { get; set; }
}