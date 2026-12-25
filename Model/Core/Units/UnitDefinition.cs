using Civ2engine.Enums;
using Civ2engine.Units;
using Model.Constants;

namespace Model.Core.Units
{
    public class UnitDefinition
    {
        public string Name { get; set; }
        public int Until { get; set; }

        /// <summary>
        /// Index of the unit type that replaces this one once it is obsolete (Leonardo's Workshop), -1 for none
        /// </summary>
        public int UpgradeTo { get; set; } = -1;
        public UnitGas Domain { get; set; }
        public int Move { get; set; }

        /// <summary>Road multiplier that Move is measured in (Cosmic.MovementMultiplier)</summary>
        public int MovementMultiplier { get; set; } = 1;
        public int Range { get; set; }
        public int Attack { get; set; }
        public int Defense { get; set; }
        public int Hitp { get; set; }
        public int Firepwr { get; set; }
        public int Cost { get; set; }
        public int Hold { get; set; }
        public AiRoleType AIrole { get; set; }
        public int Prereq { get; set; }
        public bool[] Flags { get; set; }
        public int Type { get; set; }
        /// <summary>
        /// Attack sound file name from ToT's @SOUNDS (null: the built-in sound)
        /// </summary>
        public string? AttackSound { get; set; }
        
        public bool IsSettler { get; set; }
        
        public int WorkRate { get; set; }
        public bool IsEngineer { get; set; }
        public bool[] CivCanBuild { get; set; }
        public bool[] CanBeOnMap { get; set; }
        public int MinBribe { get; set; }
        public bool Invisible { get; set; }
        public bool NonDispandable { get; set; }
        public bool UnbribaleBarb { get; set; }
        public bool NothingImpassable { get; set; }
        public bool NonExpireForBarbarian { get; set; }

        public Dictionary<UnitEffect, int> Effects { get; } = new();
        public int AttackPerTurn { get; set; }
        public bool[] CanBuildMapLink { get; set; }
        public bool[] CanUseMapLink { get; set; }
        public bool[] CanMoveWithoutLink { get; set; }
    }
}