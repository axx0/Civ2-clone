using Model.Core.Mapping;

namespace RaylibUI.RunGame.GameModes;

/// <summary>
/// What a civ knows about a tile, for the information shown about it. With the map revealed that is
/// everything, else only what the civ has seen, which can be out of date (a road that is now a railroad).
/// </summary>
public class KnownTile
{
    /// <summary>Terrain type, null if the tile has never been seen</summary>
    public string? TerrainName { get; private init; }

    public bool River { get; private init; }

    public string? SpecialsName { get; private init; }

    public IReadOnlyList<ConstructedImprovement> Improvements { get; private init; } = [];

    public bool HasCity { get; private init; }

    public static KnownTile For(Tile tile, int civId)
    {
        if (tile.Map.MapRevealed)
        {
            return new KnownTile
            {
                TerrainName = tile.Name,
                River = tile.River,
                SpecialsName = tile.SpecialsName,
                Improvements = tile.Improvements,
                HasCity = tile.CityHere != null
            };
        }

        var known = tile.PlayerKnowledge != null && civId >= 0 && civId < tile.PlayerKnowledge.Length
            ? tile.PlayerKnowledge[civId]
            : null;
        var terrain = known?.KnownTerrain;
        if (known == null || terrain == null) return new KnownTile();

        return new KnownTile
        {
            TerrainName = terrain.Name,
            River = known.River,
            SpecialsName = known.Special != -1 && known.Special < terrain.Specials.Length
                ? terrain.Specials[known.Special].Name
                : null,
            Improvements = known.Improvements,
            HasCity = known.CityHere != null
        };
    }
}
