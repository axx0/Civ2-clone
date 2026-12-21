using Model;
using Model.Controls;

namespace RaylibUI.RunGame.Commands;

public abstract class AlwaysOnCommand(GameScreen gameScreen, string commandId, Shortcut[] defaultKeys)
    : IGameCommand
{
    protected readonly GameScreen GameScreen = gameScreen;

    public string Id { get; } = commandId;

    public Shortcut[] ActivationKeys { get; set; } = defaultKeys;
    public CommandStatus Status { get; private set; } = CommandStatus.Normal;
    public MenuCommand? Command { get; set; }
    public string ErrorDialog { get; } = string.Empty;
    public IList<DialogImage>? ErrorImage { get; } = null;
    public string? Name { get; }
    public bool Checked => false;

    /// <summary>
    /// Whether the command can be used now. Disabled commands are greyed out in the menu and their shortcuts do nothing.
    /// </summary>
    protected virtual bool IsEnabled() => GameScreen.ActiveMode != GameScreen.Processing;

    public bool Update()
    {
        var enabled = IsEnabled();
        Status = enabled ? CommandStatus.Normal : CommandStatus.Invalid;
        return enabled;
    }

    public abstract void Action();
}