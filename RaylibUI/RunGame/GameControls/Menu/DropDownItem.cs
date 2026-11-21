using Model;
using Model.Controls;
using Model.Input;
using Raylib_CSharp.Colors;
using Raylib_CSharp.Fonts;
using Raylib_CSharp.Interact;
using Raylib_CSharp.Rendering;
using RaylibUI.BasicTypes.Controls;

namespace RaylibUI.RunGame.GameControls.Menu;

internal class DropDownItem : ControlGroup
{
    public const int DropdownSpacing = 35;
    private const int _paddingLeft = 35;
    private const int _paddingRight = 20;
    private readonly MenuCommand _command;
    private readonly DropdownMenu _dropdownMenu;
    private readonly int _index;
    public override bool CanFocus => true;

    public Key HotKey => _command.HotKey;

    public DropDownItem(DropdownMenu dropdownMenu, InterfaceStyle look, MenuCommand command, int index) : base(dropdownMenu,
        DropdownSpacing, NoFlex, eventTransparent: false)
    {
        _command = command;
        _dropdownMenu = dropdownMenu;
        _index = index;
        var texts = command.MenuText.Split("|");
        var textHeight = (int)TextManager.MeasureTextEx(look.MenuFont, texts[0], look.MenuFontSize, 0f).Y;
        // An unavailable command is drawn gray, but the item itself stays enabled: as in Civ2 it is still
        // highlighted by the mouse and by Up/Down, it just doesn't run (see Activate)
        Color? textColor = command.Enabled ? null : DisabledTextColor;
        Controls.Add(new LabelControl(dropdownMenu, texts[0].Replace("&", ""), true, font: look.MenuFont, fontSize: look.MenuFontSize, padding: new Padding(0, _paddingLeft, 0, 0),
            colorFront: textColor, colorShadow: textColor));
        Controls.Add(new LabelControl(dropdownMenu, texts.Length > 1 ? texts[1] : string.Empty, true, font: look.MenuFont, fontSize: look.MenuFontSize, horizontalAlignment: HorizontalAlignment.Right, padding: new Padding(0, 0, 0, _paddingRight),
            colorFront: textColor, colorShadow: textColor));
    }

    // No capture: the item under the mouse at release is the one that runs
    // (e.g. press on a menu title, drag down, release on an item)
    public override bool CapturesMouse => false;

    /// <summary>
    /// Hovering selects the item, so mouse and keyboard share one selection (Up/Down continue from here).
    /// </summary>
    public override void OnMouseEnter()
    {
        base.OnMouseEnter();
        Controller.Focused = this;
    }

    /// <summary>
    /// Items run on mouse up; disabled items do nothing and the menu stays open.
    /// </summary>
    public override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        Activate();
    }

    public override bool OnKeyPressed(KeyboardKey key)
    {
        switch (key)
        {
            case KeyboardKey.Escape:
                _dropdownMenu.Hide();
                return true;
            case KeyboardKey.Enter:
                Activate();
                return true;
        }
        return base.OnKeyPressed(key);
    }

    private void Activate()
    {
        if (_command is { Enabled: true, GameCommand: not null })
        {
            _command.GameCommand?.Action();
            _dropdownMenu.Hide();
        }
    }

    public override void Draw(bool pulse)
    {
        //Graphics.DrawRectangleLinesEx(Bounds, 1f, Color.Red);

        // The selected item's highlight is drawn by the DropdownMenu
        if (_command.GameCommand != null && _command.GameCommand.Checked)
        {
            Graphics.DrawRectangle((int)Bounds.X + 1, (int)Bounds.Y + 1, 22, Height - 2, new Color(86, 176, 250, 255));
            Graphics.DrawLine((int)Bounds.X + 8, (int)Bounds.Y + 11, (int)Bounds.X + 11, (int)Bounds.Y + 14, Color.Black);
            Graphics.DrawLine((int)Bounds.X + 11, (int)Bounds.Y + 14, (int)Bounds.X + 17, (int)Bounds.Y + 9, Color.Black);
        }
        base.Draw(pulse);
    }
}