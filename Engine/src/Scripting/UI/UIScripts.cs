using System.Text;
using Civ2engine.IO;
using Model.Core;
using Model.Core.Player;

// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable InconsistentNaming
// ReSharper disable UnusedMember.Global

namespace Civ2engine.Scripting.UI
{
    public class UIScripts
    {
        private IInterfaceCommands _uInterfaceCommands;
        private readonly StringBuilder _log;

        public UIScripts( StringBuilder log)
        {
            _log = log;
        }

        internal void Connect(IInterfaceCommands interfaceCommands)
        {
            _uInterfaceCommands = interfaceCommands;
        }

        public void text(string text)
        {
            var pop = new PopupBox
            {
                Button = new[] { Labels.Ok },
                Text = new[] { text },
                LineStyles = new[] { TextStyles.Left }
            };
            _uInterfaceCommands.ShowDialog(pop);
        }

        public Dialog createDialog()
        {
            return new Dialog(_uInterfaceCommands, _log);
        }
    }
}