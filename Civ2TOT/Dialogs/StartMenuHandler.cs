using Civ2;
using Civ2.Dialogs;
using Civ2.Dialogs.NewGame;
using Civ2.Rules;
using Model.Controls;
using Model.InterfaceActions;

namespace TOT.Dialogs;

public class StartMenuHandler() : BaseDialogHandler(Title, 0, BottomOffset)
{
    private const string Title = "STARTMENU";

    /// <summary>
    /// Vertical dialog position used by Test of Time: bottom edge this far above the bottom of the screen (centred horizontally)
    /// </summary>
    public const double BottomOffset = -0.08;

    public override IInterfaceAction HandleDialogResult(DialogResult result, Dictionary<string, ICivDialogHandler> civDialogHandlers, Civ2Interface civ2Interface)
    {   
        if (result.SelectedButton == Dialog.Button[1])
        {
            return ExitAction.Exit;
        }

        switch (result.SelectedIndex)
        {
            case 0:
                return civDialogHandlers[MainMenu.Title].Show(civ2Interface);
            default:
                //TODO: Additional cases
                break;
        }

        return new MenuAction(Dialog);
    }
}