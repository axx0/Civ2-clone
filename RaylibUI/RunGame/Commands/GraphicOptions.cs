using Model.Input;
using Civ2engine;
using Civ2engine.Enums;
using Civ2engine.IO;
using JetBrains.Annotations;
using Model;
using Model.Controls;
using Model.Core;

namespace RaylibUI.RunGame.Commands;

[UsedImplicitly]
public class GraphicOptions(GameScreen gameScreen) : IGameCommand
{
    private readonly Options _options = gameScreen.Game.Options;

    public string Id => CommandIds.GraphicOptions;
    public Shortcut[] ActivationKeys { get; set; } = { new(Key.P, ctrl: true) };
    public CommandStatus Status => CommandStatus.Normal;

    public bool Update()
    {
        return true;
    }

    /// <summary>
    /// The settings shown in the dialog, in the order of its checkboxes
    /// </summary>
    private IList<GraphicOption> _shown = [];

    public void Action()
    {
        var active = gameScreen.Main.ActiveInterface;

        // The texts come from the popup the interface names. Games list them either as options or as plain lines.
        var popup = active.GetDialog(active.GraphicOptionsPopup);
        var texts = (popup?.Options ?? popup?.Text)?.Where(t => !string.IsNullOrWhiteSpace(t)).ToList();
        if (texts == null || texts.Count == 0) return;

        _shown = active.GraphicOptionSettings.Take(texts.Count).ToList();

        // ReSharper disable once StringLiteralTypo
        gameScreen.ShowPopup("GRAPHICOPTIONS", DialogClick,
            options: texts.Take(_shown.Count).ToList(),
            checkboxStates: _shown.Select(Get).Append(Settings.MapScaling == MapScaling.Smooth).ToList(),
            extraOptions: [SmoothMapScalingText]);
    }

    private bool Get(GraphicOption option) => option switch
    {
        GraphicOption.ThroneRoom => _options.ThroneRoomGraphics,
        GraphicOption.DiplomacyScreen => _options.DiplomacyScreenGraphics,
        GraphicOption.AnimatedHeralds => _options.AnimatedHeralds,
        GraphicOption.CivilopediaForAdvances => _options.CivilopediaForAdvances,
        GraphicOption.HighCouncil => _options.HighCouncil,
        GraphicOption.WonderMovies => _options.WonderMovies,
        GraphicOption.AnimatedUnits => _options.AnimatedUnits,
        GraphicOption.AnimatedTerrain => _options.AnimatedTerrain,
        _ => false
    };

    private void Set(GraphicOption option, bool value)
    {
        switch (option)
        {
            case GraphicOption.ThroneRoom: _options.ThroneRoomGraphics = value; break;
            case GraphicOption.DiplomacyScreen: _options.DiplomacyScreenGraphics = value; break;
            case GraphicOption.AnimatedHeralds: _options.AnimatedHeralds = value; break;
            case GraphicOption.CivilopediaForAdvances: _options.CivilopediaForAdvances = value; break;
            case GraphicOption.HighCouncil: _options.HighCouncil = value; break;
            case GraphicOption.WonderMovies: _options.WonderMovies = value; break;
            case GraphicOption.AnimatedUnits: _options.AnimatedUnits = value; break;
            case GraphicOption.AnimatedTerrain: _options.AnimatedTerrain = value; break;
        }
    }

    /// <summary>
    /// Our own option (not in the game's text files)
    /// </summary>
    private const string SmoothMapScalingText = "Smooth Map Scaling";

    private void DialogClick(string button, int _, IList<bool>? checkboxes, IDictionary<string, string>? _2)
    {
        if (button != Labels.Ok) return;
        
        for (var i = 0; i < _shown.Count; i++)
        {
            Set(_shown[i], checkboxes![i]);
        }

        // Map scaling is our own checkbox, always the last one
        if (checkboxes!.Count > _shown.Count)
        {
            var scaling = checkboxes[_shown.Count] ? MapScaling.Smooth : MapScaling.Pixelated;
            if (scaling != Settings.MapScaling)
            {
                Settings.SetMapScaling(scaling);
                // Terrain tiles are always drawn at 1:1; the composed terrain picks up the setting when it is scaled
                TextureCache.ApplyMapScaling();
            }
        }
    }

    public bool Checked => false;
    public MenuCommand? Command { get; set; }
    public string ErrorDialog => string.Empty;
    public IList<DialogImage>? ErrorImage => null;
    public string? Name => "Graphic Options";
}