using Civ2engine;
using Civ2engine.Enums;
using Civ2engine.MapObjects;
using Model.Core;
using Model.Core.Mapping;
using Model.Images;
using Model.ImageSets;
using RaylibUtils;
using Raylib_CSharp.Colors;
using Raylib_CSharp.Transformations;
using Raylib_CSharp.Images;

namespace RaylibUI.RunGame.GameControls.Mapping;

public static class MapImage
{
    private static Color _replacementColour = new (255, 0, 0, 255);
    
    private static readonly (int, int)[][] CoastMap = {
        new[]{ (0,4), (3,1) }, 
        new[]{ (3,2) }, 
        new[]{ (3,4), (1,1) }, 
        new[]{ (1,2) }, 
        new[]{ (1,4), (2,1) },
        new[]{ (2,2) },
        new[]{ (2,4), (0,1) },
        new[]{ (0,2) }
    };

    public static Rectangle TileRec = new (0, 0, 64, 32);

    /// <summary>
    /// Set while drawing tiles that must show a civ's own knowledge even when the whole map is revealed
    /// (the city window's resource map)
    /// </summary>
    [ThreadStatic] internal static bool IgnoreReveal;

    private static bool IsRevealed(Map map) => map.MapRevealed && !IgnoreReveal;

    /// <summary>
    /// The terrain a civ last saw on a tile (null when the map is revealed or the civ never saw its terrain)
    /// </summary>
    private static PlayerTile? KnownTerrainOf(Tile tile, int civilizationId)
    {
        if (IsRevealed(tile.Map) || tile.PlayerKnowledge == null || civilizationId >= tile.PlayerKnowledge.Length)
        {
            return null;
        }

        var known = tile.PlayerKnowledge[civilizationId];
        return known?.KnownTerrain != null ? known : null;
    }

    internal static TerrainType KnownType(Tile tile, int civilizationId) =>
        KnownTerrainOf(tile, civilizationId)?.KnownTerrain!.Type ?? tile.Type;

    private static bool KnownRiver(Tile tile, int civilizationId) =>
        KnownTerrainOf(tile, civilizationId)?.River ?? tile.River;

    private static int KnownSpecial(Tile tile, int civilizationId) =>
        KnownTerrainOf(tile, civilizationId)?.Special ?? tile.Special;

    internal static TileDetails MakeTileGraphic(Tile tile, Map map,
        TerrainSet terrainSet, IGame game, int civilizationId)
    {
        // Terrain as the civ last saw it (the real terrain when the map is revealed)
        var type = KnownType(tile, civilizationId);
        var river = KnownRiver(tile, civilizationId);
        var special = KnownSpecial(tile, civilizationId);

        // Define base bitmap for drawing
        var tilePic = Images.ExtractBitmap(terrainSet.BaseTiles[(int)type]).Copy();

        var directNeighbours = map.DirectNeighbours(tile, true).ToArray();

        var neighbours = map.Neighbours(tile, nullForInvalid: true).ToArray();

        // Dither
        if (type != TerrainType.Ocean)
        {
            for (var index = 0; index < directNeighbours.Length; index++)
            {
                var neighbour = directNeighbours[index];
                if (neighbour != null)
                {
                    if (neighbour.IsExplored(civilizationId) || IsRevealed(map))
                    {
                        ApplyDither(tilePic, KnownType(neighbour, civilizationId), type, terrainSet.DitherMaps[index]);
                    }
                }
            }
        }
        else
        {
            //drawCoasts
            var coastIndex = new[] { 0, 0, 0, 0 };
            foreach (var (neighbour, ind) in neighbours.Zip(CoastMap))
            {
                if (neighbour != null && KnownType(neighbour, civilizationId) != TerrainType.Ocean)
                {
                    foreach (var (index, valueVariable) in ind)
                    {
                        coastIndex[index] += valueVariable;
                    }
                }
            }

            // NW+N+NE tiles
            tilePic.Draw(Images.ExtractBitmap(terrainSet.Coast[coastIndex[0], 0]), new Rectangle(0, 0, 32, 16),
                new Rectangle(16, 0, 32, 16), Color.White);

            // SW+S+SE tiles
            tilePic.Draw(Images.ExtractBitmap(terrainSet.Coast[coastIndex[1], 1]), new Rectangle(0, 0, 32, 16),
                new Rectangle(16, 16, 32, 16), Color.White);

            // SW+W+NW tiles
            tilePic.Draw(Images.ExtractBitmap(terrainSet.Coast[coastIndex[2], 2]), new Rectangle(0, 0, 32, 16),
                new Rectangle(0, 8, 32, 16), Color.White);

            // NE+E+SE tiles
            tilePic.Draw(Images.ExtractBitmap(terrainSet.Coast[coastIndex[3], 3]), new Rectangle(0, 0, 32, 16),
                new Rectangle(32, 8, 32, 16), Color.White);

            // River mouth
            // If river is next to ocean, draw river mouth on this tile.
            for (var index = 0; index < directNeighbours.Length; index++)
            {
                var neighbour = directNeighbours[index];
                if (neighbour is { River: true })
                {
                    tilePic.Draw(Images.ExtractBitmap(terrainSet.RiverMouth[index]), TileRec, TileRec, Color.White);
                }
            }
        }

        if (type is TerrainType.Forest or TerrainType.Hills or TerrainType.Mountains)
        {
            var index = 0;
            var increment = 1;
            foreach (var neighbour in directNeighbours)
            {
                if (neighbour != null && KnownType(neighbour, civilizationId) == type)
                {
                    index += increment;
                }

                increment *= 2;
            }

            tilePic.Draw(Images.ExtractBitmap(terrainSet.ImagesFor(type)[index]), TileRec,
                TileRec, Color.White);
        }

        // Draw rivers
        if (river)
        {
            var index = 0;
            var increment = 1;
            foreach (var neighbour in directNeighbours)
            {
                if (neighbour != null && (KnownRiver(neighbour, civilizationId) || KnownType(neighbour, civilizationId) == TerrainType.Ocean))
                {
                    index += increment;
                }

                increment *= 2;
            }

            tilePic.Draw(Images.ExtractBitmap(terrainSet.River[index]), TileRec, TileRec, Color.White);
        }

        // Draw shield for grasslands
        if (type == TerrainType.Grassland)
        {
            if (tile.HasShield)
            {
                tilePic.Draw(Images.ExtractBitmap(terrainSet.GrasslandShield), TileRec, TileRec, Color.White);
            }
        }
        else if (special != -1)
        {
            // Draw special resources if they exist
            tilePic.Draw(Images.ExtractBitmap(terrainSet.Specials[special][(int)type]), TileRec, TileRec,
                Color.White);
        }

        if(tile.HasGoodyHut)
        {
            // Add a goody hut if it exists on this tile.
            tilePic.Draw(Images.ExtractBitmap(terrainSet.Huts), TileRec, TileRec, Color.White);
        }    

            var tileDetails = new TileDetails { Image = tilePic };
        if (IsRevealed(tile.Map) || (tile.PlayerKnowledge != null && tile.PlayerKnowledge.Length > civilizationId &&
            tile.PlayerKnowledge[civilizationId] != null))
        {
            var improvements =
                (IsRevealed(tile.Map) ? tile.Improvements : tile.PlayerKnowledge[civilizationId].Improvements)
                .Where(ci => game.TerrainImprovements.ContainsKey(ci.Improvement))
                .OrderBy(ci => game.TerrainImprovements[ci.Improvement].Layer).ToList();

            foreach (var construct in improvements)
            {
                var improvement = game.TerrainImprovements[construct.Improvement];
                var graphics = terrainSet.ImprovementsMap[construct.Improvement];

                if (improvement.HasMultiTile)
                {
                    bool hasNeighbours = false;

                    for (int i = 0; i < neighbours.Length; i++)
                    {
                        var neighbour = neighbours[i];

                        var neighboringImprovement =
                            neighbour?.Improvements.FirstOrDefault(i =>
                                i.Improvement == construct.Improvement);
                        if (neighboringImprovement != null)
                        {
                            var index = i + 1;
                            if (index != -1)
                            {
                                if (neighboringImprovement.Level < construct.Level)
                                {
                                    tilePic.Draw(Images.ExtractBitmap(graphics.Levels[neighboringImprovement.Level, index]),
                                        TileRec, TileRec, Color.White);
                                }
                                else
                                {
                                    hasNeighbours = true;
                                    tilePic.Draw(Images.ExtractBitmap(graphics.Levels[construct.Level, index]), TileRec,
                                        TileRec, Color.White);
                                }
                            }
                        }
                    }

                    if (!hasNeighbours)
                    {
                        if (tile.CityHere is null)
                        {
                            tilePic.Draw(Images.ExtractBitmap(graphics.Levels[construct.Level, 0]), TileRec, TileRec, Color.White);
                        }
                    }
                }
                else if ((IsRevealed(tile.Map) ? tile.CityHere != null : tile.PlayerKnowledge?[civilizationId]?.CityHere != null))
                {
                    if (tile.Map.DirectNeighbours(tile)
                        .Any(t => t.Improvements.Any(i => i.Improvement == construct.Improvement)))
                    {
                        tilePic.Draw(Images.ExtractBitmap(graphics.Levels[construct.Level, 0]), TileRec, TileRec, Color.White);
                    }
                }
                else
                {
                    if (improvement.HideUnits != -1)
                    {
                        tileDetails.ForegroundElement = new UnitHidingImprovement
                        {
                            UnitDomain = (UnitGas)improvement.HideUnits,
                            UnitImage = new MemoryStorage(Images.ExtractBitmap(graphics.UnitLevels[construct.Level, 0]), improvement.Name,
                                _replacementColour),
                            Image = new MemoryStorage(Images.ExtractBitmap(graphics.Levels[construct.Level, 0]), improvement.Name,
                                _replacementColour)
                        };
                    }
                    else if (improvement.Foreground)
                    {
                        tileDetails.ForegroundElement = new ForegroundImprovement
                        {
                            Image = new MemoryStorage(Images.ExtractBitmap(graphics.Levels[construct.Level, 0]), improvement.Name)
                        };
                    }
                    else
                    {
                        tilePic.Draw(Images.ExtractBitmap(graphics.Levels[construct.Level, 0]), TileRec, TileRec, Color.White);
                    }
                }
            }
        }

        for (var index = 0; index < directNeighbours.Length; index++)
        {
            var directNeighbour = directNeighbours[index];
            if (directNeighbour != null && !(directNeighbour.IsExplored(civilizationId) || IsRevealed(map))) // Don't dither edge of map (neighbour=null)
            {
                var ditherMap = terrainSet.DitherMaps[index];
                tilePic.Draw(ditherMap.Images[^1], new Rectangle(0, 0, 32, 16),
                    new Rectangle(ditherMap.X, ditherMap.Y, 32, 16), Color.White);
            }
        }

        return tileDetails;
    }

    private static void ApplyDither(Image origImg, TerrainType neighbourType, TerrainType tileType,
        DitherMap ditherMap)
    {
        if (neighbourType == TerrainType.Ocean)
        {
            neighbourType = TerrainType.Grassland;
        }

        if (neighbourType == tileType) return;
        origImg.Draw(ditherMap.Images[(int)neighbourType], new Rectangle(0, 0, 32, 16),
            new Rectangle(ditherMap.X, ditherMap.Y, 32, 16), Color.White);
    }
}