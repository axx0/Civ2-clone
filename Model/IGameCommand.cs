using Model.Images;
using Model.Controls;
using Raylib_CSharp;

namespace Model;

public interface IGameCommand
{
    string Id { get; }
    Shortcut[] ActivationKeys { get; set; }
    CommandStatus Status { get; }
    bool Update();
    void Action();
    bool Checked { get; }
    
    MenuCommand? Command { get; set; } 
    
    string ErrorDialog { get; }
    IList<DialogImage>? ErrorImage { get; }

    /// <summary>Numbers for the %NUMBER0... placeholders of the error dialog</summary>
    IList<int>? ErrorNumbers => null;
    string? Name { get; }
}

public enum CommandStatus
{
    Priority,
    Normal,
    Default,
    Disabled,
    Invalid
}