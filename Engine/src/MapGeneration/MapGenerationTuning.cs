using System;

namespace Civ2engine
{
    /// <summary>
    /// The settings a new world is made from: what the player chose in the "Customize World" dialogs
    /// (each is the index of the option in the dialog).
    /// </summary>
    /// <param name="Landform">0 archipelago, 1 varied, 2 continents</param>
    /// <param name="Climate">0 arid, 1 normal, 2 wet</param>
    /// <param name="Temperature">0 cool, 1 temperate, 2 warm</param>
    /// <param name="Age">0 = 3 billion years (young), 1 = 4, 2 = 5 billion years (old)</param>
    public record WorldSettings(int Landform, int Climate, int Temperature, int Age);

    /// <summary>
    /// The numbers the random world is made from, in one place. The manual only describes what each option does
    /// (more polar or tropical terrain, more rivers when wet, clumped terrain in a young world...), not the numbers,
    /// so these are estimates to be tuned.
    /// </summary>
    public static class MapGenerationTuning
    {
        /// <summary>Tiles in one land mass (min inclusive, max exclusive)</summary>
        public static (int Min, int Max) IslandSize(int landform, FastRandom random) => landform switch
        {
            0 => (3, 16),
            2 => (60, 300),
            // Varied: mostly small islands, some medium ones and a few big ones
            _ => random.Next(100) switch
            {
                < 50 => (3, 16),
                < 85 => (16, 60),
                _ => (60, 200)
            }
        };

        /// <summary>
        /// Average tiles in a patch of the same terrain: a young world has big patches, an old one scattered terrain.
        /// </summary>
        public static readonly int[] TerrainPatchSize = { 14, 7, 3 };

        /// <summary>Share of the land that is mountains, per age (young worlds have more)</summary>
        public static readonly double[] MountainShare = { 0.12, 0.07, 0.04 };

        /// <summary>Share of the land that is hills, per age (old worlds have more)</summary>
        public static readonly double[] HillShare = { 0.10, 0.14, 0.18 };

        /// <summary>Share of the land that is lakes or inland seas, per age</summary>
        public static readonly double[] LakeShare = { 0.006, 0.012, 0.02 };

        /// <summary>Share of the land tiles that have a river, per climate (arid, normal, wet)</summary>
        public static readonly double[] RiverShare = { 0.04, 0.07, 0.11 };

        /// <summary>How far toward the equator the polar terrain reaches, per temperature (cool, temperate, warm)</summary>
        public static readonly double[] PolarShift = { 0.10, 0.0, -0.10 };

        /// <summary>
        /// Chances of the land terrains (indexed by <see cref="Model.Core.Mapping.TerrainType"/>, hills, mountains
        /// and ocean are never chosen here) at a latitude: 0 is the equator, 1 a pole.
        /// </summary>
        public static double[] TerrainWeights(double latitude, int climate)
        {
            var weights = new double[11];
            var arid = climate == 0 ? 1.0 : 0.0;
            var wet = climate == 2 ? 1.0 : 0.0;

            if (latitude >= 0.88)
            {
                weights[(int)Model.Core.Mapping.TerrainType.Glacier] = 8;
                weights[(int)Model.Core.Mapping.TerrainType.Tundra] = 2;
            }
            else if (latitude >= 0.76)
            {
                weights[(int)Model.Core.Mapping.TerrainType.Tundra] = 6;
                weights[(int)Model.Core.Mapping.TerrainType.Glacier] = 1.5;
                weights[(int)Model.Core.Mapping.TerrainType.Forest] = 2;
            }
            else if (latitude >= 0.40)
            {
                weights[(int)Model.Core.Mapping.TerrainType.Grassland] = 4;
                weights[(int)Model.Core.Mapping.TerrainType.Plains] = 3;
                weights[(int)Model.Core.Mapping.TerrainType.Forest] = 3;
                weights[(int)Model.Core.Mapping.TerrainType.Swamp] = 0.5 + wet;
                weights[(int)Model.Core.Mapping.TerrainType.Desert] = 1.5 * arid;
                weights[(int)Model.Core.Mapping.TerrainType.Tundra] = latitude > 0.66 ? 1 : 0;
            }
            else if (latitude >= 0.18)
            {
                weights[(int)Model.Core.Mapping.TerrainType.Plains] = 3;
                weights[(int)Model.Core.Mapping.TerrainType.Grassland] = 3;
                weights[(int)Model.Core.Mapping.TerrainType.Forest] = 1.5;
                weights[(int)Model.Core.Mapping.TerrainType.Desert] = 1 + 3 * arid;
                weights[(int)Model.Core.Mapping.TerrainType.Jungle] = 0.5 + 2 * wet;
                weights[(int)Model.Core.Mapping.TerrainType.Swamp] = 0.3 + 0.7 * wet;
            }
            else
            {
                weights[(int)Model.Core.Mapping.TerrainType.Jungle] = Math.Max(0.3, 1.5 + 4 * wet - arid);
                weights[(int)Model.Core.Mapping.TerrainType.Desert] = 1 + 4 * arid;
                weights[(int)Model.Core.Mapping.TerrainType.Plains] = 3;
                weights[(int)Model.Core.Mapping.TerrainType.Grassland] = 2.5;
                weights[(int)Model.Core.Mapping.TerrainType.Swamp] = 0.3 + wet;
            }

            return weights;
        }
    }
}
