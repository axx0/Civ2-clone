using Civ2engine;
using Civ2engine.Enums;
using Model.Core;

namespace RaylibUI;

/// <summary>
/// The sounds of a running game. Built when the game starts, from (lowest priority first)
/// the built-in sounds.lua, the rules' @SOUNDS section (ToT) and sounds.lua files in the game's folders.
/// </summary>
public class GameSounds
{
    private readonly SoundManager _manager;
    private readonly IGame _game;
    private readonly string[] _folders;
    private readonly SoundDefinitions _definitions = new();
    private readonly Random _random = new();

    // File name as written -> full path (null when not found), so each file is looked for only once
    private readonly Dictionary<string, string?> _paths = new(StringComparer.OrdinalIgnoreCase);

    /// <param name="rulesetPaths">The game's folders, scenario folder first (Ruleset.Paths)</param>
    public GameSounds(SoundManager manager, IGame game, IEnumerable<string> rulesetPaths)
    {
        _manager = manager;
        _game = game;
        var gameFolders = rulesetPaths.ToArray();
        _folders = gameFolders.Concat(Settings.SearchPaths).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

        var tot = IsTotRules(game);
        var builtIn = Path.Combine(Settings.BasePath, "Scripts", SoundDefinitions.FileName);
        if (!File.Exists(builtIn) || !_definitions.Load(builtIn, tot))
        {
            Console.WriteLine($"Built-in sounds not found ({builtIn}), there will be no unit sounds");
        }

        ApplyRulesSounds();

        // The game's root folder first and the scenario's last, so the scenario's own file wins
        foreach (var folder in gameFolders.Reverse())
        {
            var file = Path.Combine(folder, SoundDefinitions.FileName);
            if (File.Exists(file) && !string.Equals(Path.GetFullPath(file), Path.GetFullPath(builtIn),
                    StringComparison.OrdinalIgnoreCase))
            {
                _definitions.Load(file, tot);
            }
        }
    }

    private bool Enabled => _game.Options.SoundEffects;

    /// <summary>
    /// ToT's @IMPROVE list has Transporter at ID 35, where MGE has SS Structural
    /// </summary>
    private static bool IsTotRules(IGame game) =>
        game.Rules.Improvements.Length > 35 &&
        string.Equals(game.Rules.Improvements[35].Name, "Transporter", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Play a sound that doesn't depend on the unit (see <see cref="SoundEvents"/>)
    /// </summary>
    public void Play(string eventName)
    {
        if (!Enabled || !_definitions.Events.TryGetValue(eventName, out var cue)) return;
        PlayCue(cue, 1);
    }

    /// <summary>
    /// Play the sound of a built improvement, by its ID in RULES.TXT. Picks one of the listed files at random when there are several.
    /// </summary>
    public void PlayImprovement(int improvementId)
    {
        if (!Enabled || !_definitions.Improvements.TryGetValue(improvementId, out var files) || files.Length == 0) return;
        PlayCue(SoundCue.Single(files[_random.Next(files.Length)]), 1);
    }

    /// <summary>
    /// Play a unit's sound for an event (see <see cref="SoundEvents"/>)
    /// </summary>
    /// <param name="cycles">Number of attack animation cycles (how often a repeated part plays)</param>
    public void PlayUnit(int unitType, string eventName, int cycles = 1)
    {
        if (!Enabled) return;
        var cue = GetUnitCue(unitType, eventName);
        if (cue != null)
            PlayCue(cue, cycles);
    }

    /// <summary>
    /// Play the attack sound of a unit (the air combat one when the defender is an air unit)
    /// </summary>
    public void PlayAttack(int attackerType, int defenderType, int cycles)
    {
        var defenderIsAir = defenderType >= 0 && defenderType < _game.Rules.UnitTypes.Length &&
                            _game.Rules.UnitTypes[defenderType].Domain == UnitGas.Air;
        PlayUnit(attackerType, defenderIsAir ? SoundEvents.AttackAir : SoundEvents.Attack, cycles);
    }

    private SoundCue? GetUnitCue(int unitType, string eventName)
    {
        var domain = DomainOf(unitType);
        if (eventName == SoundEvents.AttackAir)
        {
            // A unit without its own air combat sound uses its normal attack sound
            return _definitions.Units.TryGetValue(unitType, out var own) &&
                   (own.TryGetValue(SoundEvents.AttackAir, out var cue) || own.TryGetValue(SoundEvents.Attack, out cue))
                ? cue
                : _definitions.ForUnit(unitType, domain, SoundEvents.AttackAir) ??
                  _definitions.ForUnit(unitType, domain, SoundEvents.Attack);
        }

        return _definitions.ForUnit(unitType, domain, eventName);
    }

    private UnitGas DomainOf(int unitType) =>
        unitType >= 0 && unitType < _game.Rules.UnitTypes.Length ? _game.Rules.UnitTypes[unitType].Domain : UnitGas.Ground;

    /// <summary>
    /// A ToT @SOUNDS file replaces the main (repeated) part of the unit's attack sounds. Lines with
    /// &lt;none&gt; and files that can't be found keep the built-in sound.
    /// </summary>
    private void ApplyRulesSounds()
    {
        var unitTypes = _game.Rules.UnitTypes;
        for (var type = 0; type < unitTypes.Length; type++)
        {
            var file = unitTypes[type].AttackSound;
            if (string.IsNullOrWhiteSpace(file) || FindFile(file) == null) continue;

            var domain = unitTypes[type].Domain;
            var attack = _definitions.ForUnit(type, domain, SoundEvents.Attack);
            var attackAir = GetUnitCue(type, SoundEvents.AttackAir);

            if (!_definitions.Units.TryGetValue(type, out var events))
            {
                events = new Dictionary<string, SoundCue>(StringComparer.OrdinalIgnoreCase);
                _definitions.Units[type] = events;
            }

            events[SoundEvents.Attack] = ReplaceMain(attack, file);
            events[SoundEvents.AttackAir] = ReplaceMain(attackAir, file);
        }
    }

    private static SoundCue ReplaceMain(SoundCue? cue, string file) =>
        cue == null ? SoundCue.Single(file) : cue with { Main = file };

    private void PlayCue(SoundCue cue, int cycles)
    {
        var steps = cue.Steps(cycles)
            .Select(s => FindFile(s.File) is { } path ? s with { File = path } : (SoundStep?)null)
            .OfType<SoundStep>()
            .ToList();
        if (steps.Count == 0) return;

        if (steps is [{ MaxSeconds: null } single])
            _manager.Effects.Play(single.File);
        else
            _manager.Effects.PlaySequence(steps);
    }

    private string? FindFile(string name)
    {
        if (!_paths.TryGetValue(name, out var path))
        {
            path = SoundManager.FindSound(name, _folders);
            _paths[name] = path;
        }
        return path;
    }
}
