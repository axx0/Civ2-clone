namespace Model.Core.Mapping;


public class PlayerTile
{
    public PlayerTile(Tile real)
    {
        SetTerrainFrom(real);

        if (real.CityHere != null)
        {
            CityHere = new CityInfo
            {
                Name = real.CityHere.Name,
                Size = real.CityHere.Size,
                OwnerId = real.CityHere.OwnerId,
                Occupied = real.UnitsHere.Count > 0,
                Disorder = real.CityHere.CivilDisorder
            };
        }


        Improvements = real.Improvements.Select(i => new ConstructedImprovement
            { Improvement = i.Improvement, Level = i.Level, Group = i.Group }).ToList();

    }

    public PlayerTile()
    {
        Improvements = new List<ConstructedImprovement>();
    }

    /// <summary>Copies the terrain details of the tile as they are now (called when the civ sees the tile)</summary>
    public void SetTerrainFrom(Tile real)
    {
        KnownTerrain = real.Terrain;
        Special = real.Special;
        Resource = real.Resource;
        River = real.River;
        Owner = real.Owner;
    }

    /// <summary>Terrain type as last seen (null = never seen)</summary>
    public Terrain? KnownTerrain { get; set; }
    public int Special { get; set; } = -1;
    public bool Resource { get; set; }
    public bool River { get; set; }
    public int Owner { get; set; } = -1;

    public CityInfo? CityHere { get; set; }
    public List<ConstructedImprovement> Improvements { get; set; }
}

