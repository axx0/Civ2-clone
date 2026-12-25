using Civ2engine.IO;
using Model;
using Model.Controls;
using Model.Core.Units;
using Model.Input;
using Raylib_CSharp.Colors;
using Raylib_CSharp.Interact;
using RaylibUI.BasicTypes;
using RaylibUI.BasicTypes.Controls;
using RaylibUI.Controls;
using Civ2engine.Enums;

namespace RaylibUI.RunGame;

public class SelectUnitDialog : DynamicSizingDialog
{
    public const int InnerWidth = 514;
    public const int RowHeight = 46;
    public const int MaxRows = 9;
    private static readonly float UnitScale = ImageUtils.ZoomScale(-1);

    private readonly Listbox _listbox;
    private readonly IList<Unit> _units;
    private readonly Action<Unit?> _onClosed;
    private int _selected;
    private bool _done;

    public SelectUnitDialog(Main host, IList<Unit> units, Action<Unit?> onClosed) :
        base(host, Labels.For(Civ2engine.LabelIndex.SelectUnitToActivate), InnerWidth + 4, new Point(0, 0))
    {
        UseStatusPanelWallpaper = true;
        _units = units;
        _onClosed = onClosed;
        var ui = host.ActiveInterface;

        var groups = units.Select(unit => new ListboxGroup
        {
            Height = RowHeight,
            Elements =
            [
                new ListboxGroupElement
                {
                    Image = new DialogUnit(unit) { Scale = UnitScale, Stacked = false }
                },
                new ListboxGroupElement
                {
                    Text = $" {unit.Owner.Adjective} {unit.Name} ({unit.HomeCity?.Name ?? "NONE"})",
                    VerticalAlignment = VerticalAlignment.Center
                }
            ]
        }).ToList();

        _listbox = new Listbox(this)
        {
            Looks = TransparentLooks(ui.GetListboxLooks(ListboxType.Default)),
            Rows = Math.Min(units.Count, MaxRows),
            SelectionFrameColor = new Color(223, 223, 223, 255),
            Groups = groups
        };
        _listbox.ItemSelected += (_, e) =>
        {
            _selected = e.Index;
        };

        var layout = new TableLayout();
        layout.Add(_listbox, 1, 1, new Padding(2, 2, 2, 2), stretch: true);
        Controls.Add(new TableLayoutPanel(this) { TableLayout = layout });

        var menuBar = new ControlGroup(this);
        foreach (var text in (string[])[Labels.Ok, Labels.Cancel])
        {
            var button = new Button(this, text);
            button.Click += (_, _) => Finish(text == Labels.Ok);
            menuBar.AddChild(button);
        }

        Controls.Add(menuBar);
        SetButtons(menuBar);
        Focused = _listbox;
    }


    private static ListboxLooks TransparentLooks(ListboxLooks l) => new()
    {
        BoxBackgroundColor = Color.Blank,
        BoxLineColor = Color.Blank,
        Font = l.Font,
        FontSize = l.FontSize,
        TextColorFront = new Color(51, 51, 51, 255),
        TextColorShadow = new Color(191, 191, 191, 255),
        TextShadowOffset = l.TextShadowOffset,
        SelectedTextFont = l.SelectedTextFont,
        SelectedTextBackgroundColor = l.SelectedTextBackgroundColor,
        SelectedTextColorFront = l.SelectedTextColorFront,
        SelectedTextColorShadow = l.SelectedTextColorShadow,
        SelectedTextShadowOffset = l.SelectedTextShadowOffset
    };

    private void Finish(bool ok)
    {
        if (_done) return;
        _done = true;
        _onClosed(ok && _selected >= 0 && _selected < _units.Count ? _units[_selected] : null);
    }

    public override void OnKeyPress(KeyboardKey key)
    {
        switch (key)
        {
            case KeyboardKey.Enter:
            case KeyboardKey.KpEnter:
                Finish(true);
                return;
            case KeyboardKey.Escape:
                Finish(false);
                return;
        }

        base.OnKeyPress(key);
    }
}
