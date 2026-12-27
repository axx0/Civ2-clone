using System.Collections.Generic;
using System.Linq;
using Model.Constants;
using Model.Core.Cities;
using Neo.IronLua;
// ReSharper disable UnusedMember.Global
// ReSharper disable InconsistentNaming

namespace Civ2engine.Scripting.ScriptObjects;

public class CityImprovement
{
    private readonly Improvement _improvement;

    public CityImprovement(Improvement improvement)
    {
        _improvement = improvement;
    }
    
    public void addTerrainEffect(LuaTable values)
    {
        var effect = new CityTerrainEffect
        {
            Resource = (int)values[nameof(CityTerrainEffect.Resource)],
            Value = (int)values[nameof(CityTerrainEffect.Value)]
        };
        if (((IDictionary<object, object>)values).TryGetValue(nameof(CityTerrainEffect.Terrain), out var terrain))
        {
            effect.Terrain = (int)terrain;
        }
        if (((IDictionary<object, object>)values).TryGetValue(nameof(CityTerrainEffect.Improvement), out var improvement))
        {
            effect.Improvement = (int)improvement;
        }
        if (((IDictionary<object, object>)values).TryGetValue(nameof(CityTerrainEffect.Action), out var action))
        {
            effect.Action = (int)action;
        }    
        if (((IDictionary<object, object>)values).TryGetValue(nameof(CityTerrainEffect.Level), out var level))
        {
            effect.Level = (int)level;
        }
        _improvement.TerrainEffects.Add(effect);
    }

    /// <summary>
    /// Adds a happiness effect, e.g.
    /// <c>addHappinessEffect({ Effect = civ.core.Effects.ContentFace, Value = 1, Tech = 56 })</c>.
    /// Optional: Tech, Government, Scope (civ.core.Scope), Doubles, Provides.
    /// </summary>
    public void addHappinessEffect(LuaTable values)
    {
        var table = (IDictionary<object, object>)values;
        var effect = new HappinessEffect
        {
            Effect = (Effects)System.Convert.ToInt32(values[nameof(HappinessEffect.Effect)]),
            Value = table.ContainsKey(nameof(HappinessEffect.Value)) ? System.Convert.ToInt32(values[nameof(HappinessEffect.Value)]) : 0
        };
        if (table.TryGetValue(nameof(HappinessEffect.Tech), out var tech)) effect.Tech = System.Convert.ToInt32(tech);
        if (table.TryGetValue(nameof(HappinessEffect.Government), out var government)) effect.Government = System.Convert.ToInt32(government);
        if (table.TryGetValue(nameof(HappinessEffect.Scope), out var scope)) effect.Scope = (WonderEffectScope)System.Convert.ToInt32(scope);
        if (table.TryGetValue(nameof(HappinessEffect.Doubles), out var doubles)) effect.Doubles = System.Convert.ToInt32(doubles);
        if (table.TryGetValue(nameof(HappinessEffect.Provides), out var provides)) effect.Provides = System.Convert.ToInt32(provides);
        _improvement.HappinessEffects.Add(effect);
    }

    /// <summary>
    /// A wonder acts as if the cities it reaches had an improvement, e.g.
    /// <c>addProvidedImprovement({ Improvement = 3, Scope = civ.core.Scope.Civilization })</c>.
    /// </summary>
    public void addProvidedImprovement(LuaTable values)
    {
        var table = (IDictionary<object, object>)values;
        var provided = new ProvidedImprovement
        {
            Improvement = System.Convert.ToInt32(values[nameof(ProvidedImprovement.Improvement)])
        };
        if (table.TryGetValue(nameof(ProvidedImprovement.Scope), out var scope)) provided.Scope = (WonderEffectScope)System.Convert.ToInt32(scope);
        _improvement.ProvidedImprovements.Add(provided);
    }

    /// <summary>
    /// The city needs one of these improvements (indexes in the rules) before it can build this one, e.g.
    /// <c>addRequiredImprovement({ 5 })</c> (Bank: Marketplace) or <c>addRequiredImprovement({ 15, 16 })</c> (Factory or
    /// Manufacturing Plant). Several calls all have to be met.
    /// </summary>
    public void addRequiredImprovement(LuaTable values)
    {
        var group = ((IDictionary<object, object>)values).Values.Select(v => System.Convert.ToInt32(v)).ToArray();
        if (group.Length > 0) _improvement.RequiredImprovements.Add(group);
    }

    /// <summary>
    /// One of these terrain types (0 Desert ... 5 Mountains ... 10 Ocean) must be inside the city radius to build this one, e.g.
    /// <c>addRequiredTerrain({ 5 })</c>.
    /// </summary>
    public void addRequiredTerrain(LuaTable values)
    {
        _improvement.RequiredTerrain.AddRange(((IDictionary<object, object>)values).Values.Select(v => System.Convert.ToInt32(v)));
    }

    public Dictionary<Effects, int> Effects => _improvement.Effects;
}