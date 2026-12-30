using System;
using Model.Core.Mapping;

namespace Civ2engine.MapObjects
{
    public static class Utilities
    {
        /// <summary>
        /// Compute the square Euclidean distance between to tiles
        /// </summary>
        /// <param name="startTile"></param>
        /// <param name="tile"></param>
        /// <returns></returns>
        internal static double DistanceTo(Tile startTile, Tile tile)
        {
            if(startTile == tile) return 0;
            if (startTile.Map.Flat)
            {
                return Math.Pow(startTile.X - tile.X, 2) + Math.Pow(startTile.Y - tile.Y, 2);
            }
            var diffX = Math.Abs(startTile.X - tile.X);
            var diffY = startTile.Y - tile.Y;
            return Math.Sqrt(Math.Pow(Math.Min(diffX, startTile.Map.XDim - diffX), 2) + Math.Pow(diffY, 2));
        }

        /// <summary>
        /// Number of squares (moves) between two tiles of the same map, diagonals counting as one; a tile of another map is
        /// <see cref="int.MaxValue"/> away. The x coordinate of a tile is twice its column plus one for the odd rows.
        /// </summary>
        internal static int SquaresBetween(Tile startTile, Tile tile)
        {
            if (startTile.Map != tile.Map) return int.MaxValue;
            var diffX = Math.Abs(startTile.X - tile.X);
            if (!startTile.Map.Flat)
            {
                diffX = Math.Min(diffX, startTile.Map.XDim - diffX);
            }
            return (diffX + Math.Abs(startTile.Y - tile.Y)) / 2;
        }
    }
}