using Civ2engine.Enums;
using Neo.IronLua;

namespace RaylibUI;

/// <summary>
/// Which sound belongs to which event, read from sounds.lua files. Loading another file replaces
/// the entries it has (per event, domain, unit and improvement) and keeps the rest.
/// </summary>
public class SoundDefinitions
{
    public const string FileName = "sounds.lua";

    /// <summary>
    /// Sounds that don't depend on a unit (Move, IllegalMove, ...)
    /// </summary>
    public Dictionary<string, SoundCue> Events { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Sounds for units without their own entry
    /// </summary>
    public Dictionary<UnitGas, Dictionary<string, SoundCue>> Domains { get; } = new();

    /// <summary>
    /// Sounds by unit type index
    /// </summary>
    public Dictionary<int, Dictionary<string, SoundCue>> Units { get; } = new();

    /// <summary>
    /// Sound played when an improvement is built, by improvement ID (its position in @IMPROVE in RULES.TXT).
    /// One file, or several to pick one at random. An empty list means no sound.
    /// </summary>
    public Dictionary<int, string[]> Improvements { get; } = new();

    /// <summary>
    /// Run a sounds.lua file and add the entries it returns (replacing existing ones).
    /// The script can read the global "tot", which is true for ToT rules and selects the improvement IDs.
    /// </summary>
    /// <returns>false if the file couldn't be run</returns>
    public bool Load(string path, bool tot)
    {
        try
        {
            var environment = new Lua().CreateEnvironment();
            dynamic globals = environment;
            globals.tot = tot;

            environment.DoChunk(File.ReadAllText(path), Path.GetFileName(path));

            // The file stores its table in the global "soundConfig" (see sounds.lua)
            object? config = globals.soundConfig;
            if (config is not LuaTable root)
            {
                Console.WriteLine($"{path}: the file must return a table");
                return false;
            }

            ReadEvents(Get(root, "events"), Events);

            foreach (var domain in Pairs(Get(root, "domains")))
            {
                if (domain.Key is not string domainName || ParseDomain(domainName) is not { } gas)
                {
                    Console.WriteLine($"{path}: unknown domain '{domain.Key}' (use Land, Sea or Air)");
                    continue;
                }
                ReadEvents(domain.Value, GetOrAdd(Domains, gas));
            }

            foreach (var unit in Pairs(Get(root, "units")))
            {
                if (!TryInt(unit.Key, out var type) || type < 0)
                {
                    Console.WriteLine($"{path}: '{unit.Key}' is not a unit type index");
                    continue;
                }
                ReadEvents(unit.Value, GetOrAdd(Units, type));
            }

            foreach (var improvement in Pairs(Get(root, "improvements")))
            {
                if (!TryInt(improvement.Key, out var id) || id < 0)
                {
                    Console.WriteLine($"{path}: '{improvement.Key}' is not an improvement ID");
                    continue;
                }
                Improvements[id] = ReadFiles(improvement.Value);
            }

            return true;
        }
        catch (Exception e)
        {
            Console.WriteLine($"Sound definitions could not be read from {path}: {e}");
            return false;
        }
    }

    /// <summary>
    /// The sound for a unit event: the unit's own entry first, then its domain's
    /// </summary>
    public SoundCue? ForUnit(int type, UnitGas domain, string eventName)
    {
        if (Units.TryGetValue(type, out var unitEvents) && unitEvents.TryGetValue(eventName, out var cue))
            return cue;
        if (Domains.TryGetValue(domain, out var domainEvents) && domainEvents.TryGetValue(eventName, out cue))
            return cue;
        return null;
    }

    private static void ReadEvents(object? table, Dictionary<string, SoundCue> target)
    {
        foreach (var property in Pairs(table))
        {
            if (property.Key is not string name) continue;

            var cue = ReadCue(property.Value);
            if (cue != null)
            {
                target[name] = cue;
            }
            else if (property.Value is null or string)
            {
                // null or "" means no sound (e.g. a scenario switching a built-in sound off)
                target[name] = SoundCue.Silent;
            }
        }
    }

    private static string[] ReadFiles(object? value)
    {
        if (value is string)
        {
            return Text(value) is { } single ? new[] { single } : Array.Empty<string>();
        }

        // The entries are copied with foreach: LINQ would copy them with LuaTable.CopyTo, which throws
        var entries = new List<KeyValuePair<object, object>>();
        foreach (var pair in Pairs(value))
        {
            entries.Add(pair);
        }

        return entries
            .OrderBy(v => TryInt(v.Key, out var index) ? index : int.MaxValue)
            .Select(v => Text(v.Value))
            .OfType<string>()
            .ToArray();
    }

    private static SoundCue? ReadCue(object? value)
    {
        switch (value)
        {
            case string file:
                return string.IsNullOrWhiteSpace(file) ? null : SoundCue.Single(file.Trim());

            case LuaTable:
                var start = Text(Get(value, "start"));
                var loop = Text(Get(value, "loop"));
                var stop = Text(Get(value, "stop"));
                var sound = Text(Get(value, "sound"));
                var main = loop ?? sound;
                if (start == null && main == null && stop == null) return null;
                return new SoundCue(start, main, loop != null, stop);

            default:
                return null;
        }
    }

    private static string? Text(object? value) =>
        value is string text && !string.IsNullOrWhiteSpace(text) ? text.Trim() : null;

    private static object? Get(object? table, string key) =>
        table is LuaTable luaTable ? luaTable[key] : null;

    /// <summary>
    /// The key/value pairs of a Lua table (none when the value isn't a table)
    /// </summary>
    private static IEnumerable<KeyValuePair<object, object>> Pairs(object? table) =>
        table is IEnumerable<KeyValuePair<object, object>> pairs ? pairs : [];

    /// <summary>
    /// Lua numbers can be stored as int or double; table keys like [2] are unit and improvement IDs
    /// </summary>
    private static bool TryInt(object? key, out int value)
    {
        value = 0;
        switch (key)
        {
            case int i:
                value = i;
                return true;
            case long l:
                value = (int)l;
                return true;
            case double d when d == Math.Floor(d):
                value = (int)d;
                return true;
            case string s when int.TryParse(s, out var parsed):
                value = parsed;
                return true;
            default:
                return false;
        }
    }

    private static UnitGas? ParseDomain(string name) => name.ToLowerInvariant() switch
    {
        "land" or "ground" => UnitGas.Ground,
        "sea" => UnitGas.Sea,
        "air" => UnitGas.Air,
        _ => null
    };

    private static Dictionary<string, SoundCue> GetOrAdd<TKey>(Dictionary<TKey, Dictionary<string, SoundCue>> dictionary, TKey key)
        where TKey : notnull
    {
        if (!dictionary.TryGetValue(key, out var events))
        {
            events = new Dictionary<string, SoundCue>(StringComparer.OrdinalIgnoreCase);
            dictionary[key] = events;
        }
        return events;
    }
}
