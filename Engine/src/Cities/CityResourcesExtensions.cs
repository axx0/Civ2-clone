using System;
using System.Linq;
using System.Security.AccessControl;
using Model.Constants;
using Model.Core.Cities;

namespace Civ2engine;

public static class CityResourcesExtensions
{
    private static decimal GetMultiplier(this City city, Effects effect)
    {
        // Improvements that wonders provide count too (the SETI Program: a Research Lab in every city)
        return (100 + city.ImprovementsWithProvided()
            .Where(i => i.Effects.ContainsKey(effect))
            .Select(b => b.Effects[effect]).Sum()) / 100m;
    }

    private static bool NoCommerce(this City city) => city.Owner.GovernmentEffect(GovernmentEffects.NoCommerce) > 0;

    private static int GetBaseScience(this City city)
    {
        // The rate that counts can be lower than the one set (Fundamentalism), the rest of the trade goes to tax
        return city.Trade * city.Owner.EffectiveScienceRate / 100;
    }

    public static int GetScience(this City city)
    {
        if (city.NoCommerce()) return 0;
        var specialistScience = city.CountSpecialists(SpecialistType.Scientist) * CitySpecialists.ScientistScience;
        // Fundamentalism loses part of all its science
        var kept = (100 - city.Owner.ScienceLostPercent) / 100m;
        return (int)((city.GetBaseScience() + specialistScience) * kept * city.GetMultiplier(Effects.ScienceMultiplier));
    }

    private static int GetBaseLuxury(this City city)
    {
        // Under Anarchy the trade is lost, only the entertainers make luxury
        return city.NoCommerce() ? 0 : city.Trade * city.Owner.LuxRate / 100;
    }

    public static int GetLuxury(this City city)
    {
        var specialistLuxury = city.CountSpecialists(SpecialistType.Entertainer) * CitySpecialists.EntertainerLuxury;
        return (int)((city.GetBaseLuxury() + specialistLuxury) * city.GetMultiplier(Effects.LuxMultiplier));
    }

    /// <summary>
    /// Formula should always round excess into tax
    /// </summary>
    public static int GetTax(this City city)
    {
        if (city.NoCommerce()) return 0;
        var specialistTax = city.CountSpecialists(SpecialistType.Taxman) * CitySpecialists.TaxmanTax;
        var tax = (int)((city.Trade - GetBaseLuxury(city) - GetBaseScience(city) + specialistTax) *
                        GetMultiplier(city, Effects.TaxMultiplier));
        return tax + city.GetTithes();
    }

    /// <summary>
    /// Fundamentalism: one gold for each citizen that the improvements of the city (not the wonders) make content
    /// </summary>
    // TODO: research these in the Civ2 rules (they are decided without a source for now):
    // - does the Oracle's doubling of content effects (Temples) also double the tithes? (Not now.)
    // - does a Cathedral that Michelangelo's Chapel provides give tithes? (Not now: it is not a real improvement of the city.)
    // - are the tithes multiplied by the tax multipliers (Marketplace, Bank, Stock Exchange)? (Not now: they are added afterwards.)
    public static int GetTithes(this City city)
    {
        var owner = city.Owner;
        if (owner.GovernmentEffect(GovernmentEffects.Tithes) <= 0) return 0;
        return city.Improvements.Where(i => !i.IsWonder).Sum(i => owner.ContentCitizensFrom(i));
    }

    /// <summary>
    /// The city has Capitalization in production: its surplus shields are turned into gold instead of building something
    /// </summary>
    public static bool IsCapitalizing(this City city) =>
        city.ItemInProduction is Civ2engine.Production.BuildingProductionOrder { Improvement: var improvement } &&
        improvement.Effects.ContainsKey(Effects.ShieldsToGold);

    /// <summary>
    /// The gold the city's shields give this turn with Capitalization (one gold for each surplus shield)
    /// </summary>
    public static int GetCapitalizationGold(this City city) =>
        city.IsCapitalizing() && !city.CivilDisorder ? Math.Max(0, city.Production) : 0;

    /// <summary>
    /// Tax plus the gold from Capitalization
    /// </summary>
    public static int GetIncome(this City city) => city.GetTax() + city.GetCapitalizationGold();

    public static int GetResourceValues(this City city, string name)
    {
        return name switch
        {
            "Science" => city.GetScience(),
            "Lux" => city.GetLuxury(),
            "Tax" => city.GetTax(),
            "Shields" => city.Production,
            "Food" => city.SurplusHunger,
            _ => throw new NotSupportedException()
        };
    }
    
    public static ResourceValues GetConsumableResourceValues(this City city, string resourceName)
    {
        switch (resourceName)
        {
            case "Food":
                return city.SurplusHunger > 0
                    ? new ResourceValues(consumption: city.Food, surplus: city.SurplusHunger, loss: 0)
                    : new ResourceValues(consumption: city.Food, surplus: 0, loss: -city.SurplusHunger);
            case "Shields":
                return new ResourceValues(consumption: city.Support, surplus: city.Production, loss: city.Waste);
            case "Trade":
                return new ResourceValues(consumption: city.Trade, surplus: 0, loss: city.Corruption);
            default:
                throw new NotImplementedException();
        }
    }
}