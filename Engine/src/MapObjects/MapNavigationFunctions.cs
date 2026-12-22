using System;
using System.Collections.Generic;
using System.Linq;
using Model.Core.Mapping;

namespace Civ2engine.MapObjects;

public static class MapNavigationFunctions
{
    // The offsets around a tile only depend on whether its row is odd, so they are built once for each of the two row types.
    private static int[][][] ForBothRows(Func<int, int[][]> build) => [build(0), build(1)];

    private static int[][] CityRadiusFor(int odd) =>
    [
        [0, -2],
        [-1 + odd, -1],
        [-1, 0],
        [-1 + odd, 1],
        [0, 2],
        [odd, 1],
        [1, 0],
        [odd, -1],
        [odd, 3],
        [1 + odd, 1],
        [1 + odd, -1],
        [odd, -3],
        [-1, -2],
        [-1, 2],
        [1, 2],
        [1, -2],
        [0, 0],
        [-1 + odd, -3],
        [-2 + odd, -1],
        [-2 + odd, 1],
        [-1 + odd, 3],
    ];

    private static int[][] DirectFor(int evenOdd) =>
    [
        [0 + evenOdd, -1], //0
        [0 + evenOdd, 1], //1
        [-1 + evenOdd, 1], //2
        [-1 + evenOdd, -1] //3
    ];

    private static int[][] FirstRingFor(int odd) =>
    [
        [odd, -1],
        [1, 0],
        [odd, 1],
        [0, 2],
        [-1 + odd, 1],
        [-1, 0],
        [-1 + odd, -1],
        [0, -2],
    ];

    private static int[][] SecondRingFor(int odd) =>
    [
        [odd, -3],
        [1, -2],
        [1 + odd, -1],
        [2, 0],
        [1 + odd, 1],
        [1, 2],
        [odd, 3],
        [0, 4],
        [odd - 1, 3],
        [-1, 2],
        [-2 + odd, 1],
        [-2, 0],
        [-2 + odd, -1],
        [-1, -2],
        [odd - 1, -3],
        [0, -4],
    ];

    private static readonly int[][][] CityRadiusOffsets = ForBothRows(CityRadiusFor);
    private static readonly int[][][] DirectOffsets = ForBothRows(DirectFor);
    private static readonly int[][][] FirstRingOffsets = ForBothRows(FirstRingFor);
    private static readonly int[][][] SecondRingOffsets = ForBothRows(SecondRingFor);
    private static readonly int[][][] TwoSpaceOffsets = ForBothRows(odd => [.. FirstRingFor(odd), .. SecondRingFor(odd)]);

    private static readonly int[][] DiagonalOffsets =
    [
        [1, 0], // Right
        [0, 2], // Down
        [-1, 0], // Left
        [0, -2] // Up
    ];

    public static IEnumerable<Tile?> CityRadius(this Map map, Tile tile, bool nullForInvalid = false)
    {
        return TilesAround(map, tile, CityRadiusOffsets[tile.Odd], nullForInvalid);
    }

    public static IEnumerable<Tile> DirectNeighbours(this Map map, Tile candidate, bool nullForInvalid = false)
    {
        return TilesAround(map, candidate, DirectOffsets[candidate.Odd], nullForInvalid);
    }

    public static IEnumerable<Tile> DiagonalNeighbours(this Map map, Tile candidate, bool nullForInvalid = false)
    {
        return TilesAround(map, candidate, DiagonalOffsets, nullForInvalid);
    }

    public static IEnumerable<Tile>
        Neighbours(this Map map, Tile candidate, bool twoSpaces = false,
            bool nullForInvalid = false)
    {
        var offsets = twoSpaces ? TwoSpaceOffsets[candidate.Odd] : FirstRingOffsets[candidate.Odd];
        return TilesAround(map, candidate, offsets, nullForInvalid);
    }

    public static IEnumerable<Tile> SecondRing(this Map map, Tile candidate, bool nullForInvalid = false)
    {
        return TilesAround(map, candidate, SecondRingOffsets[candidate.Odd], nullForInvalid);
    }

    /// <summary>
    /// The tile at an offset from a tile's position (in the x and y of the tile array), wrapping around the map
    /// if it's round. Null when that is outside the map.
    /// </summary>
    private static Tile? TileAtOffset(Map map, int centreX, int centreY, int[] offset)
    {
        var x = centreX + offset[0];
        var y = centreY + offset[1];

        if (y < 0 || y >= map.YDim)
        {
            return null;
        }

        if (x < 0 || x >= map.XDim)
        {
            if (map.Flat)
            {
                return null;
            }

            x += x < 0 ? map.XDim : -map.XDim;
        }

        return map.Tile[x, y];
    }

    private static IEnumerable<Tile> TilesAround(Map map, Tile centre, int[][] offsets,
        bool nullForInvalid = false)
    {
        var centreX = (centre.X - centre.Odd) / 2;
        var centreY = centre.Y;
        foreach (var offset in offsets)
        {
            var tile = TileAtOffset(map, centreX, centreY, offset);
            if (tile == null)
            {
                if (nullForInvalid)
                {
                    yield return null;
                }

                continue;
            }

            yield return tile;
        }
    }

    public static void SetAsStartingLocation(this Map map, Tile tile, int ownerId)
    {
        tile.SetExplored(ownerId);

        foreach (var radiusTile in CityRadius(map, tile))
        {
            radiusTile!.SetExplored(ownerId);
        }
    }

    private static bool HasCityOrUnitOf(Tile tile, int civId)
    {
        return tile.CityHere != null && tile.CityHere.Owner.Id == civId
               || tile.UnitsHere.Count > 0 && tile.UnitsHere[0].Owner.Id == civId;
    }

    public static bool IsCurrentlyVisible(this Map map, Tile tile, int toWho)
    {
        if (map.MapRevealed) return true;
        if (!tile.IsExplored(toWho)) return false;

        if (HasCityOrUnitOf(tile, toWho)) return true;

        var centreX = (tile.X - tile.Odd) / 2;
        var centreY = tile.Y;

        // Cities and units next to the tile see it
        foreach (var offset in FirstRingOffsets[tile.Odd])
        {
            var near = TileAtOffset(map, centreX, centreY, offset);
            if (near != null && HasCityOrUnitOf(near, toWho)) return true;
        }

        // Cities, and units that see two tiles away, one ring further
        foreach (var offset in SecondRingOffsets[tile.Odd])
        {
            var far = TileAtOffset(map, centreX, centreY, offset);
            if (far == null) continue;

            if (far.CityHere != null && far.CityHere.Owner.Id == toWho) return true;

            foreach (var unit in far.UnitsHere)
            {
                if (unit.Owner.Id == toWho && unit.TwoSpaceVisibility) return true;
            }
        }

        return false;
    }
}
