using System;
using System.Collections.Generic;
using Civ2engine.Enums;
using Model.Core.Mapping;

namespace Civ2engine.Events
{
    public class MapEventArgs : EventArgs
    {
        public MapEventType EventType { get; }
        public List<Tile> TilesChanged { get; set; }

        public int[] MapStartXy, MapDrawSq;
        public int Zoom, Xshift;

        /// <summary>Tile to centre the map view on (CenterOnTile)</summary>
        public Tile? CenterTile { get; set; }

        /// <summary>When true, CenterOnTile also moves the player's active tile to CenterTile</summary>
        public bool MoveActiveTile { get; set; }


        public MapEventArgs(MapEventType eventType)
        {
            EventType = eventType;
        }
    }
}
