using System.Collections.Generic;
using Model.Constants;
using Model.Core.GameRules;

// ReSharper disable UnusedMember.Global
// ReSharper disable InconsistentNaming

namespace Civ2engine.Scripting.ScriptObjects;

/// <summary>
/// A government as the scripts see it (<c>civ.getGovernment(n)</c>). Its rules are effects, e.g.
/// <c>civ.getGovernment(2).Effects.Add(civ.core.GovernmentEffects.MaxRate, 70)</c>.
/// </summary>
public class GovernmentApi(Government government)
{
    public Dictionary<GovernmentEffects, int> Effects => government.Effects;
}
