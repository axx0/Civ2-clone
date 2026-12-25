using System;
using System.Collections.Generic;
using System.Linq;
using Civ2engine.MapObjects;
using Model.Core.Mapping;

namespace Civ2engine
{
    /// <summary>
    /// Gives the land of a new random world its terrain, hills and mountains, lakes and rivers
    /// (the land masses themselves are made by <see cref="MapGenerator"/>).
    /// </summary>
    public static class TerrainGenerator
    {
        /// <param name="map">The map, its land tiles all still the same terrain</param>
        /// <param name="islands">The land masses; lakes are taken out of them</param>
        /// <param name="oceans">Sea tiles; the lakes are added to them</param>
        /// <param name="terrains">The terrains of the rules, by <see cref="TerrainType"/></param>
        public static void Apply(Map map, IList<IslandDetails> islands, ISet<Tile> oceans, Terrain[] terrains,
            WorldSettings world, FastRandom random)
        {
            AssignTerrain(map, islands, terrains, world, random);
            AddMountainsAndHills(map, islands, terrains, world, random);
            AddLakes(map, islands, oceans, terrains, world, random);
            AddRivers(map, islands, world, random);

            // Goody huts are where the map's pattern puts them, but only on land
            foreach (var tile in islands.SelectMany(i => i.Tiles))
            {
                tile.RefreshGoodyHut();
            }
        }

        /// <summary>0 at the equator, 1 at a pole (of the tile's row)</summary>
        private static double Latitude(Map map, Tile tile)
        {
            var middle = (map.YDim - 1) / 2.0;
            return middle <= 0 ? 0 : Math.Abs(tile.Y - middle) / middle;
        }

        private static int ChooseWeighted(double[] weights, FastRandom random)
        {
            var total = weights.Sum();
            if (total <= 0) return (int)TerrainType.Grassland;
            var roll = random.NextFloat() * total;
            for (var i = 0; i < weights.Length; i++)
            {
                roll -= weights[i];
                if (roll < 0) return i;
            }

            return (int)TerrainType.Grassland;
        }

        /// <summary>
        /// Patches of terrain: seeds are spread over each land mass, each gets a terrain that suits its latitude and
        /// grows over the tiles around it. The younger the world the bigger the patches.
        /// </summary>
        private static void AssignTerrain(Map map, IList<IslandDetails> islands, Terrain[] terrains, WorldSettings world,
            FastRandom random)
        {
            var patchSize = MapGenerationTuning.TerrainPatchSize[Math.Clamp(world.Age, 0, 2)];
            var polarShift = MapGenerationTuning.PolarShift[Math.Clamp(world.Temperature, 0, 2)];

            double Lat(Tile tile) => Math.Clamp(Latitude(map, tile) + polarShift, 0, 1);

            foreach (var island in islands)
            {
                var tiles = island.Tiles;
                if (tiles.Count == 0) continue;
                var inIsland = new HashSet<Tile>(tiles);

                var seedCount = Math.Max(1, tiles.Count / patchSize);
                var seeds = random.Shuffle(tiles.ToList()).Take(seedCount).ToList();

                var chosen = new Dictionary<Tile, int>();
                var frontier = new List<Tile>();
                foreach (var seed in seeds)
                {
                    chosen[seed] = ChooseWeighted(MapGenerationTuning.TerrainWeights(Lat(seed), world.Climate), random);
                    frontier.Add(seed);
                }

                // Grow the patches, picking a random edge tile each time so their shapes aren't regular
                while (frontier.Count > 0)
                {
                    var index = random.Next(frontier.Count);
                    var current = frontier[index];
                    frontier[index] = frontier[^1];
                    frontier.RemoveAt(frontier.Count - 1);

                    foreach (var neighbour in map.DirectNeighbours(current))
                    {
                        if (!inIsland.Contains(neighbour) || chosen.ContainsKey(neighbour)) continue;
                        chosen[neighbour] = chosen[current];
                        frontier.Add(neighbour);
                    }
                }

                foreach (var tile in tiles)
                {
                    var latitude = Lat(tile);
                    var type = chosen.GetValueOrDefault(tile, (int)TerrainType.Grassland);
                    var polarType = type is (int)TerrainType.Glacier or (int)TerrainType.Tundra;

                    if (latitude >= 0.88)
                    {
                        type = (int)TerrainType.Glacier;
                    }
                    else if (polarType && latitude < 0.5)
                    {
                        // A patch grown from far away: not polar terrain here
                        type = ChooseWeighted(MapGenerationTuning.TerrainWeights(latitude, world.Climate), random);
                    }

                    tile.Terrain = terrains[type];
                }
            }
        }

        private static bool IsPlain(Tile tile) =>
            tile.Type is not (TerrainType.Ocean or TerrainType.Glacier or TerrainType.Mountains or TerrainType.Hills);

        /// <summary>
        /// Mountains in chains with hills beside them, and some hills of their own. A young world has more mountains,
        /// an old one more hills.
        /// </summary>
        private static void AddMountainsAndHills(Map map, IList<IslandDetails> islands, Terrain[] terrains,
            WorldSettings world, FastRandom random)
        {
            var age = Math.Clamp(world.Age, 0, 2);
            foreach (var island in islands)
            {
                var candidates = island.Tiles.Where(t => t.Type != TerrainType.Glacier).ToList();
                if (candidates.Count < 4) continue;

                var mountainTarget = (int)Math.Round(candidates.Count * MapGenerationTuning.MountainShare[age]);
                var hillTarget = (int)Math.Round(candidates.Count * MapGenerationTuning.HillShare[age]);
                var mountains = 0;
                var hills = 0;

                var attempts = 0;
                while (mountains < mountainTarget && attempts++ < mountainTarget * 10 + 10)
                {
                    var current = random.ChooseFrom(candidates);
                    var length = random.Next(3, 9);
                    for (var step = 0; step < length && mountains < mountainTarget; step++)
                    {
                        if (current.Type != TerrainType.Mountains)
                        {
                            current.Terrain = terrains[(int)TerrainType.Mountains];
                            mountains++;
                        }

                        var next = map.Neighbours(current)
                            .Where(t => t.Type != TerrainType.Ocean && t.Type != TerrainType.Glacier).ToList();
                        if (next.Count == 0) break;
                        current = random.ChooseFrom(next);
                    }
                }

                // Foothills
                var mountainTiles = candidates.Where(t => t.Type == TerrainType.Mountains).ToList();
                foreach (var mountain in mountainTiles)
                {
                    foreach (var neighbour in map.Neighbours(mountain))
                    {
                        if (hills >= hillTarget) break;
                        if (IsPlain(neighbour) && random.Next(2) == 0)
                        {
                            neighbour.Terrain = terrains[(int)TerrainType.Hills];
                            hills++;
                        }
                    }
                }

                // Hills on their own, in small groups
                attempts = 0;
                while (hills < hillTarget && attempts++ < hillTarget * 10 + 10)
                {
                    var current = random.ChooseFrom(candidates);
                    var groupSize = random.Next(1, 5);
                    for (var step = 0; step < groupSize && hills < hillTarget; step++)
                    {
                        if (IsPlain(current))
                        {
                            current.Terrain = terrains[(int)TerrainType.Hills];
                            hills++;
                        }

                        var next = map.Neighbours(current).Where(IsPlain).ToList();
                        if (next.Count == 0) break;
                        current = random.ChooseFrom(next);
                    }
                }
            }
        }

        /// <summary>
        /// Single tiles of water inside the land, none touching another or the sea.
        /// </summary>
        private static void AddLakes(Map map, IList<IslandDetails> islands, ISet<Tile> oceans, Terrain[] terrains,
            WorldSettings world, FastRandom random)
        {
            var share = MapGenerationTuning.LakeShare[Math.Clamp(world.Age, 0, 2)];
            foreach (var island in islands)
            {
                var target = (int)Math.Round(island.Tiles.Count * share);
                if (target == 0) continue;

                var candidates = island.Tiles.Where(t =>
                    t.Type is not (TerrainType.Glacier or TerrainType.Mountains) &&
                    map.Neighbours(t).Count() == 8 &&
                    map.Neighbours(t).All(n => n.Type != TerrainType.Ocean)).ToList();
                random.Shuffle(candidates);

                var lakes = 0;
                foreach (var tile in candidates)
                {
                    if (lakes >= target) break;
                    // Made earlier lakes could be next to this one now
                    if (map.Neighbours(tile).Any(n => n.Type == TerrainType.Ocean)) continue;

                    tile.Terrain = terrains[(int)TerrainType.Ocean];
                    island.Tiles.Remove(tile);
                    oceans.Add(tile);
                    lakes++;
                }
            }
        }

        private static bool CanHaveRiver(Tile tile) =>
            tile.Type is not (TerrainType.Ocean or TerrainType.Glacier or TerrainType.Mountains);

        /// <summary>
        /// Rivers start inland, preferably in the highlands, and run tile by tile toward the nearest water
        /// (sea or lake), joining other rivers on the way. Rivers that get stuck are not kept.
        /// </summary>
        private static void AddRivers(Map map, IList<IslandDetails> islands, WorldSettings world, FastRandom random)
        {
            var landTiles = islands.SelectMany(i => i.Tiles).ToList();
            var target = (int)Math.Round(landTiles.Count * MapGenerationTuning.RiverShare[Math.Clamp(world.Climate, 0, 2)]);
            if (target == 0) return;

            // Steps from the nearest water, through the land
            var distance = new int[map.XDim, map.YDim];
            var queue = new Queue<Tile>();
            foreach (var tile in landTiles)
            {
                if (map.DirectNeighbours(tile).Any(n => n.Type == TerrainType.Ocean))
                {
                    distance[tile.XIndex, tile.Y] = 1;
                    queue.Enqueue(tile);
                }
            }

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var neighbour in map.DirectNeighbours(current))
                {
                    if (neighbour.Type == TerrainType.Ocean || distance[neighbour.XIndex, neighbour.Y] != 0) continue;
                    distance[neighbour.XIndex, neighbour.Y] = distance[current.XIndex, current.Y] + 1;
                    queue.Enqueue(neighbour);
                }
            }

            int Distance(Tile tile) => distance[tile.XIndex, tile.Y];

            var sources = landTiles.Where(t => CanHaveRiver(t) && Distance(t) >= 3).ToList();
            var highland = sources.Where(t => t.Type == TerrainType.Hills ||
                                              map.Neighbours(t).Any(n => n.Type is TerrainType.Hills or TerrainType.Mountains))
                .ToList();
            if (sources.Count == 0) return;

            var riverTiles = 0;
            var attempts = 0;
            while (riverTiles < target && attempts++ < target * 20 + 20)
            {
                var start = highland.Count > 0 && random.Next(100) < 70
                    ? random.ChooseFrom(highland)
                    : random.ChooseFrom(sources);
                if (start.River) continue;

                var path = new List<Tile> { start };
                var visited = new HashSet<Tile> { start };
                var current = start;
                var finished = false;
                for (var step = 0; step < 200; step++)
                {
                    if (Distance(current) == 1)
                    {
                        finished = true; // next to water
                        break;
                    }

                    var options = map.DirectNeighbours(current)
                        .Where(n => CanHaveRiver(n) && !visited.Contains(n)).ToList();
                    var downhill = options.Where(n => Distance(n) < Distance(current)).ToList();
                    var sideways = options.Where(n => Distance(n) == Distance(current)).ToList();

                    List<Tile> pool;
                    if (sideways.Count > 0 && downhill.Count > 0 && random.Next(100) < 25) pool = sideways;
                    else pool = downhill;
                    if (pool.Count == 0) break;

                    current = random.ChooseFrom(pool);
                    visited.Add(current);
                    path.Add(current);
                    if (current.River)
                    {
                        finished = true; // joined another river
                        break;
                    }
                }

                if (!finished) continue;

                foreach (var tile in path.Where(t => !t.River))
                {
                    tile.River = true;
                    riverTiles++;
                }
            }
        }
    }
}
