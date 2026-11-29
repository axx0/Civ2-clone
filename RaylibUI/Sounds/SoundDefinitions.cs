using System.Text.Json;
using Civ2engine.Enums;

namespace RaylibUI;

/// <summary>
/// Which sound belongs to which event, read from Sounds.json files. Loading another file replaces
/// the entries it has (per unit and per event) and keeps the rest.
/// </summary>
public class SoundDefinitions
{
    public const string FileName = "Sounds.json";

    private static readonly JsonDocumentOptions JsonOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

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
    /// Add the entries of a Sounds.json file (replacing existing ones)
    /// </summary>
    /// <returns>false if the file couldn't be read</returns>
    public bool Load(string path)
    {
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path), JsonOptions);
            var root = document.RootElement;

            if (root.TryGetProperty("Events", out var events))
            {
                ReadEvents(events, Events);
            }

            if (root.TryGetProperty("Domains", out var domains) && domains.ValueKind == JsonValueKind.Object)
            {
                foreach (var domain in domains.EnumerateObject())
                {
                    var gas = ParseDomain(domain.Name);
                    if (gas == null)
                    {
                        Console.WriteLine($"{path}: unknown domain '{domain.Name}' (use Land, Sea or Air)");
                        continue;
                    }
                    ReadEvents(domain.Value, GetOrAdd(Domains, gas.Value));
                }
            }

            if (root.TryGetProperty("Units", out var units) && units.ValueKind == JsonValueKind.Object)
            {
                foreach (var unit in units.EnumerateObject())
                {
                    if (!int.TryParse(unit.Name, out var type) || type < 0)
                    {
                        Console.WriteLine($"{path}: '{unit.Name}' is not a unit type index");
                        continue;
                    }
                    ReadEvents(unit.Value, GetOrAdd(Units, type));
                }
            }

            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            Console.WriteLine($"Sound definitions could not be read from {path}: {e.Message}");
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

    private static void ReadEvents(JsonElement element, Dictionary<string, SoundCue> target)
    {
        if (element.ValueKind != JsonValueKind.Object) return;

        foreach (var property in element.EnumerateObject())
        {
            var cue = ReadCue(property.Value);
            if (cue != null)
            {
                target[property.Name] = cue;
            }
            else if (property.Value.ValueKind is JsonValueKind.Null or JsonValueKind.String)
            {
                // null or "" means no sound (e.g. a scenario switching a built-in sound off)
                target[property.Name] = SoundCue.Silent;
            }
        }
    }

    private static SoundCue? ReadCue(JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.String:
                var file = value.GetString();
                return string.IsNullOrWhiteSpace(file) ? null : SoundCue.Single(file.Trim());

            case JsonValueKind.Object:
                var start = GetFile(value, "Start");
                var end = GetFile(value, "End");
                var repeat = GetFile(value, "Repeat");
                var main = repeat ?? GetFile(value, "Sound");
                if (start == null && main == null && end == null) return null;
                return new SoundCue(start, main, repeat != null, end);

            default:
                return null;
        }
    }

    private static string? GetFile(JsonElement value, string name)
    {
        foreach (var property in value.EnumerateObject())
        {
            if (!property.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
            var file = property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString() : null;
            return string.IsNullOrWhiteSpace(file) ? null : file.Trim();
        }
        return null;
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
