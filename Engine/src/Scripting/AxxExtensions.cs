using System;
using System.Collections.Generic;
using System.Text;
using Civ2engine.Enums;
using Civ2engine.Units;
using Model.Constants;
using Model.Core;
using Model.Core.GameRules;
using Model.Core.Mapping;
using Neo.IronLua;

// ReSharper disable UnusedMember.Global

namespace Civ2engine.Scripting
{
    public class AxxExtensions
    {
        private readonly Game _game;
        private readonly StringBuilder _log;

        public AxxExtensions(Game game, StringBuilder log)
        {
            _game = game;
            _log = log;
        }

        public EffectsMap Effects { get; } = new();

        public WonderEffectScopeMap Scope { get; } = new();
        
        public UnitEffectMap UnitEffects { get; } = new();

        public GovernmentEffectMap GovernmentEffects { get; } = new();
        
        public UnitDomainMap UnitDomain { get; } = new();

        public ResourceList Resources { get; } = new();

        public TerrainImprovements Improvements { get; } = new();
        public void OnCivInit(Func<Civilization, object> action)
        {
            _game.OnCivEvent += (sender, args) =>
            {
                if (args.EventType != CivEventType.Created) return;

                try
                {
                    action(args.Civ);
                }
                catch(LuaException ex)
                {
                    _log.AppendLine("Error running onCivInit for " + args.Civ.TribeName);
                    _log.AppendLine(ex.Message);
                }
            };
        }

        public Rules Rules => _game.Rules;

        public IDictionary<int, TerrainImprovement> TerrainImprovements => _game.TerrainImprovements;
    }

    public class TerrainImprovements
    {
        public int Irrigation = ImprovementTypes.Irrigation;
        public int Mining = ImprovementTypes.Mining;
        public int Road = ImprovementTypes.Road;
        public int Fortress = ImprovementTypes.Fortress;
        public int Pollution = ImprovementTypes.Pollution;
        public int Airbase = ImprovementTypes.Airbase;
    }

    public class ResourceList
    {
        public int Food = ImprovementConstants.Food;
        public int Shields = ImprovementConstants.Shields;
        public int Trade = ImprovementConstants.Trade;
    }


    public class WonderEffectScopeMap
    {
        public int City = (int)Model.Core.Cities.WonderEffectScope.City;
        public int Continent = (int)Model.Core.Cities.WonderEffectScope.Continent;
        public int Civilization = (int)Model.Core.Cities.WonderEffectScope.Civilization;
        public int Global = (int)Model.Core.Cities.WonderEffectScope.Global;
    }

    public class UnitDomainMap
    {
        public int Land = (int)UnitGas.Ground;
        public int Sea = (int)UnitGas.Sea;
        public int Air = (int)UnitGas.Air;
        public int Special = (int)UnitGas.Special;
    }

    public class EffectsMap
    {
        public Effects Unique = Effects.Unique;
        public Effects Capital = Effects.Capital;
        public Effects FoodStorage = Effects.FoodStorage;
        public Effects Veteran = Effects.Veteran;
        public Effects ContentFace = Effects.ContentFace;
        public Effects HappyFace = Effects.HappyFace;
        public Effects NoUnhappy = Effects.NoUnhappy;
        public Effects TaxMultiplier = Effects.TaxMultiplier;
        public Effects LuxMultiplier = Effects.LuxMultiplier;
        public Effects ScienceMultiplier = Effects.ScienceMultiplier;
        public Effects Walled = Effects.Walled;
        public Effects AirDefence = Effects.AirDefence;
        public Effects SeaDefence = Effects.SeaDefence;
        public Effects MissileDefence = Effects.MissileDefence;
        public Effects ReduceCorruption = Effects.ReduceCorruption;
        public Effects ShieldMultiplier = Effects.ShieldMultiplier;
        public Effects PowerPlantMultiplier = Effects.PowerPlantMultiplier;

        public Effects OceanRequired = Effects.OceanRequired;
        
        public Effects EliminateIndustrialPollution = Effects.EliminateIndustrialPollution;
        public Effects IndustrialPollutionModifier = Effects.IndustrialPollutionModifier;
        public Effects EliminatePopulationPollution = Effects.EliminatePopulationPollution;
        public Effects SeaMovement = Effects.SeaMovement;
        public Effects SafeTriremes = Effects.SafeTriremes;
        public Effects GreatLibrary = Effects.GreatLibrary;
        public Effects BarbarianDefence = Effects.BarbarianDefence;
        public Effects VeteranOnWin = Effects.VeteranOnWin;
        public Effects UnitUpgrade = Effects.UnitUpgrade;
        public Effects FreeUpkeep = Effects.FreeUpkeep;
        public Effects FreeAdvances = Effects.FreeAdvances;
        public Effects EnablesUnit = Effects.EnablesUnit;
        public Effects RevealsMap = Effects.RevealsMap;
        public Effects RaisesSizeLimit = Effects.RaisesSizeLimit;
        public Effects ShieldsToGold = Effects.ShieldsToGold;
        public Effects ReducesUnitUnhappiness = Effects.ReducesUnitUnhappiness;
        public Effects PopulationPollutionModifier = Effects.PopulationPollutionModifier;
        public Effects AllGovernmentsAvailable = Effects.AllGovernmentsAvailable;
        public Effects ShortAnarchy = Effects.ShortAnarchy;

        public Effects Epoch = Effects.EpochTech;

    }

    public class GovernmentEffectMap
    {
        public GovernmentEffects MaxRate = GovernmentEffects.MaxRate;
        public GovernmentEffects NoCommerce = GovernmentEffects.NoCommerce;
        public GovernmentEffects NoUpkeep = GovernmentEffects.NoUpkeep;
        public GovernmentEffects Tithes = GovernmentEffects.Tithes;
        public GovernmentEffects MartialLawPerUnit = GovernmentEffects.MartialLawPerUnit;
        public GovernmentEffects MartialLawMaxUnits = GovernmentEffects.MartialLawMaxUnits;
        public GovernmentEffects UnhappyPerUnitAbroad = GovernmentEffects.UnhappyPerUnitAbroad;
        public GovernmentEffects FreeUnitsAbroad = GovernmentEffects.FreeUnitsAbroad;
        public GovernmentEffects PoliceRelief = GovernmentEffects.PoliceRelief;
        public GovernmentEffects RequiresAdvance = GovernmentEffects.RequiresAdvance;
        public GovernmentEffects NotChoosable = GovernmentEffects.NotChoosable;
        public GovernmentEffects OedoCycle = GovernmentEffects.OedoCycle;
        public GovernmentEffects OedoOffset = GovernmentEffects.OedoOffset;
        public GovernmentEffects MaxAnarchyTurns = GovernmentEffects.MaxAnarchyTurns;
    }

    public class UnitEffectMap
    {
        public UnitEffect Partisan = UnitEffect.Partisan;
        public UnitEffect SdiVulnerable = UnitEffect.SDIVulnerable;
        
        public UnitEffect Fanatics = UnitEffect.Fanatics;
        public UnitEffect FreeSupport = UnitEffect.FreeSupport;
        public UnitEffect RequiresGovernment = UnitEffect.RequiresGovernment;
        public UnitEffect NoWarUnhappiness = UnitEffect.NoWarUnhappiness;
    }
}