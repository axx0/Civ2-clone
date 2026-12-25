using Civ2engine;
using Model.Core.Cities;
using Model.Core.GoodyHuts;
using Model.Core.GoodyHuts.Outcomes;
using Model.Core.Units;

namespace Model.Core.Mapping
{
    public class Tile : IMapItem
    {
        private City? _workedBy;

        public int Owner { get; set; } = -1;
        
        private Terrain _terrain;

        public int X { get; }
        public int Y { get; }

        public int Z { get;}

        public int Odd { get; }

        public Terrain Terrain
        {
            get => _terrain;
            set
            {
                if (_terrain == value) return;
                _terrain = value;
                if (Special != -1 && Special < _terrain.Specials.Length)
                {
                    EffectiveTerrain = _terrain.Specials[Special];
                }
                else
                {
                    EffectiveTerrain = _terrain;
                }
            }
        }

        public Map Map { get; }
        public int XIndex { get; }

        public ITerrain EffectiveTerrain { get; private set; }

        public TerrainType Type => Terrain.Type;

        /// <summary>
        /// The index of the special terrain type, if any. -1 for none, 0 for the first special, 1 for the second special, etc.
        /// </summary>
        public int Special { get; }

        // Get special resource type based on map seed & tile location
        public Tile(int x, int y, Terrain terrain, int seed, Map map, int xIndex, bool[] visibility)
        {
            Explored = visibility;
        
            // Courtesy of Civfanatics
            // https://forums.civfanatics.com/threads/is-there-really-no-way-to-do-this-add-resources-on-map.518649/#post-13002282
            X = x;
            Y = y;
            Z = map.MapIndex;
            Odd = y % 2;
            Map = map;
            XIndex = xIndex;

            HasShield = HasSheild();

            // Special resource type based on map seed & tile location
            var a = (X + Y) >> 1;
            var b = X - a;
            var c = 13 * (b >> 2) + 11 * ((X + Y) >> 3) + seed;
            
            if ((a & 3) + 4 * (b & 3) != (c & 15))
            {
                Special = -1;
            }
            else
            {
                var d = 1 << ((seed >> 4) & 3);
                Special = (d & a) == (d & b) ? 1 : 0;
            }

            if(terrain.Type != TerrainType.Ocean && !terrain.Impassable && CalculateGoodyHut(seed))
            {
                IsGoodyHutTile = true;
                _goodyHut = new GoodyHut();
            }

            // Terrain must be set after special to get the correct EffectiveTerrain type for specials
            Terrain = terrain;
        }

        /// <summary>
        /// Puts a goody hut here if the map's hut pattern has one and the terrain allows it, and takes it away
        /// if not. Call after the terrain of a new map was decided (the constructor only sees the first terrain).
        /// </summary>
        public void RefreshGoodyHut()
        {
            if (Terrain.Type != TerrainType.Ocean && !Terrain.Impassable && CalculateGoodyHut(Map.ResourceSeed))
            {
                IsGoodyHutTile = true;
                _goodyHut ??= new GoodyHut();
            }
            else
            {
                IsGoodyHutTile = false;
                _goodyHut = null;
            }
        }

        private bool CalculateGoodyHut(int seed)
        {
            // https://apolyton.net/forum/miscellaneous/archives/civ2-strategy-archive/80739-location-of-huts
            // https://apolyton.net/forum/miscellaneous/archives/civ2-strategy-archive/48020-hut-pattern
            // This one seems pretty close to matching the forums for hut locations.
            var nSum = (X + Y) / 2;
            var nDiff = (X - Y) / 2;
            nDiff = (nDiff + 4096) % 4096;
            var hash = (nSum / 4 * 11) + (nDiff / 4 * 13 + 8);
            hash = (hash + seed) % 32;
            var expectedHash = (nSum % 4) + (nDiff % 4) * 4;

            return hash == expectedHash;
        }

        public bool HasShield { get; }
        
        private GoodyHut? _goodyHut;
        public bool IsGoodyHutTile { get; private set; }
        public bool HasGoodyHut 
        {
            get 
            { 
                return IsGoodyHutTile && _goodyHut != null;
            }
        }
        
        public GoodyHutOutcomeResult ConsumeGoodyHut(Unit unit, FastRandom random)
        {
            var outcome = _goodyHut?.Trigger(unit, random);
            _goodyHut = null; // Consume / remove the goody hut from the game.
            return outcome;
        }

        private bool HasSheild()
        {
            // Formula for determining where grassland shield is based on X-Y coords
            int rez4 = (Y / 2 + 2 * (Y % 2)) % 4;
            int rez3 = 8 - 2 * (rez4 % 4);

            int rez = (X - (Y % 2) + rez3) % 8;
            return rez < 4;
        }

        // From RULES.TXT
        public string Name => _terrain.Name;
        public string? SpecialsName => Special != -1 && Special < _terrain.Specials.Length ? _terrain.Specials[Special].Name : null;

        public int MoveCost => EffectiveTerrain.MoveCost;
        public double Defense => (River ? EffectiveTerrain.Defense + 1 : EffectiveTerrain.Defense) / 2.0;

        
        public bool Resource { get; set; }
        public bool River { get; set; }
        public bool IsUnitPresent => UnitsHere.Count > 0;
        public bool IsCityPresent => CityHere != null;
        public int Island { get; set; }
        public decimal Fertility { get; set; } = -1;
        
        /// <summary>
        /// Marks the tile as explored by the civ (ever seen). Explored tiles always have the civ's last-known snapshot.
        /// </summary>
        public void SetExplored(int civId, bool explored = true)
        {
            if (Explored.Length <= civId)
            {
                Explored = Explored.Concat(Enumerable.Repeat(false, civId - Explored.Length +1)).ToArray();
            }

            Explored[civId] = explored;

            if (explored)
            {
                if (PlayerKnowledge == null || PlayerKnowledge.Length <= civId)
                {
                    var knowledge = new PlayerTile?[civId + 1];
                    PlayerKnowledge?.CopyTo(knowledge, 0);
                    PlayerKnowledge = knowledge;
                }

                PlayerKnowledge[civId] ??= new PlayerTile(this);
            }
        }

        /// <summary>
        /// True if the civ has explored this tile at some point (it may not be visible now)
        /// </summary>
        public bool IsExplored(int civId)
        {
            return civId < Explored.Length && Explored[civId];
        }

        public List<Unit> UnitsHere { get; } = new();

        public City? CityHere { get; set; }

        public City? WorkedBy
        {
            get => _workedBy;
            set
            {
                if (value != _workedBy)
                {
                    if (CityHere != null)
                    {
                        //Tile with a city on it can only be worked by that city.
                        value?.WorkedTiles.Remove(this);
                        _workedBy = CityHere;
                    }
                    else
                    {
                        _workedBy?.WorkedTiles.Remove(this);
                        _workedBy = value;
                    }
                }

                if (_workedBy?.WorkedTiles.Contains(this) == false)
                {
                    _workedBy.WorkedTiles.Add(this);
                }

                if (_workedBy != null)
                {
                    Owner = _workedBy.OwnerId;
                }
            }
        }

        public List<ConstructedImprovement> Improvements { get; init; } = new();

        public List<ActiveEffect> EffectsList { get; } = new();
        
        public PlayerTile?[]? PlayerKnowledge { get; set; }

        /// <summary>Per civ: tile has been explored (null PlayerKnowledge = unexplored)</summary>
        public bool[] Explored { get; set; }

        public bool HasGoodieHut { get; set; }
    }
}