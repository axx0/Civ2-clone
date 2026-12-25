using Civ2engine;
using Model;
using Model.Controls;
using Model.Core;
using Raylib_CSharp.Fonts;
using Raylib_CSharp.Interact;
using Raylib_CSharp.Windowing;
using RaylibUI.BasicTypes;
using RaylibUI.BasicTypes.Controls;
using RaylibUI.Controls;
using RaylibUI.Dialogs;
using System.Linq;
using System.Numerics;
using Civ2engine.IO;

namespace RaylibUI;

public class CivDialog : DynamicSizingDialog
{
    private readonly IUserInterface _active;
    private readonly TableLayoutPanel _innerPanel;
    private readonly IList<LabeledTextBox> _textBoxes;
    private readonly Action<string, int, IList<bool>?, IDictionary<string, string>?> _handleButtonClick;
    private readonly OptionsPanel? _optionsPanel;
    private readonly Listbox? _listbox;
    private int _selectedIndex = -1;
    private readonly ImageBox _imageBox;
    private readonly Action? _playButtonSound;

    /// <param name="playButtonSound">Played when a button closes the dialog (null: no sound)</param>
    public CivDialog(Main host, DialogElements dialog, Action<string, int, IList<bool>?, IDictionary<string, string>?> handleButtonClick,
        Action? playButtonSound = null) :
        base(host, DialogUtils.ReplacePlaceholders(dialog.Title, dialog.ReplaceStrings, dialog.ReplaceNumbers),
            dialog.Width == null ? host.ActiveInterface.DefaultDialogWidth : (int)(1.5 * dialog.Width),
            dialog.X != null || dialog.Y != null ? new Point(dialog.X ?? 0 / Window.GetScreenWidth(),
            dialog.Y ?? 0 / Window.GetScreenHeight()) : dialog.DialogPos)
    {
        _active = host.ActiveInterface;
        _handleButtonClick = handleButtonClick;
        _playButtonSound = playButtonSound;

        var innerLayout = new TableLayout();
        var layoutRow = 0;

        if (dialog.Image is { Count: > 0 })
        {
            _imageBox = new ImageBox(this, dialog.Image) { Margin = new Padding(2) };
            SetImage(_imageBox);
        }

        var maxTextWidth = 0;
        if (dialog.Text?.Count > 0)
        {
            var texts = dialog.Text;
            var styles = dialog.LineStyles;

            // Group left-aligned texts
            int i = 0;
            while (i < texts.Count - 1)
            {
                i++;
                if (styles[i - 1] == TextStyles.Left && styles[i] == TextStyles.Left)
                {
                    texts[i] = $"{texts[i - 1]} {texts[i]}";
                    texts.RemoveAt(i - 1);
                    styles.RemoveAt(i - 1);
                    i = 0;
                }
            }

            // Replace %STRING, %NUMBER
            texts = texts.Select(t => DialogUtils.ReplacePlaceholders(t, dialog.ReplaceStrings, dialog.ReplaceNumbers)).ToList();
            texts = texts.Select(t => t.Replace("_", " ")).ToList();

            // First make center and own line labels as they determine dialog width
            List<LabelControl> nonWrappedLabels = [];
            for (var j = 0; j < texts.Count; j++)
            {
                if (styles[j] != TextStyles.Left)
                {
                    nonWrappedLabels.Add(new LabelControl(this,
                        string.IsNullOrEmpty(texts[j]) && styles[j] == TextStyles.LeftOwnLine ? " " : texts[j],    // Add space if ^ is the only character 
                        false,
                        horizontalAlignment: styles[j] == TextStyles.Centered ? HorizontalAlignment.Center : HorizontalAlignment.Left,
                        font: _active.Look.LabelFont, fontSize: _active.Look.LabelFontSize, colorFront: _active.Look.LabelColour, colorShadow: _active.Look.LabelShadowColour, shadowOffset: new Vector2(1, 1)));
                }
            }

            maxTextWidth = GetInnerPanelWidthFromText(nonWrappedLabels, dialog.Width ?? 0);

            // Make wrapped labels and adjust width of all labels
            List<LabelControl> textLabels = [];
            for (var j = 0; j < texts.Count; j++)
            {
                if (styles[j] == TextStyles.Left)
                {
                    var wrappedTexts = DialogUtils.GetWrappedTexts(texts[j], maxTextWidth, _active.Look.LabelFont, _active.Look.LabelFontSize);

                    foreach (var text in wrappedTexts)
                    {
                        var wrappedLabel = new LabelControl(this,
                            string.IsNullOrEmpty(text) ? " " : text,    // Add space if ^ is the only character 
                            false,
                            horizontalAlignment: styles[j] == TextStyles.Centered ? HorizontalAlignment.Center : HorizontalAlignment.Left,
                            font: _active.Look.LabelFont, fontSize: _active.Look.LabelFontSize,
                            colorFront: _active.Look.LabelColour, colorShadow: _active.Look.LabelShadowColour, shadowOffset: new Vector2(1, 1));

                        innerLayout.Add(wrappedLabel, layoutRow++, 1);
                    }

                }
                else
                {
                    // Stretched so centered text is centered across the whole content width
                    var label = nonWrappedLabels[0];
                    innerLayout.Add(label, layoutRow++, 1, stretch: true);
                    nonWrappedLabels.RemoveAt(0);
                }
            }
        }

        if (dialog.ListboxDef != null)
        {
            _listbox = new Listbox(this);
            _listbox.VerticalScrollbar = dialog.ListboxDef.VerticalScrollbar ?? _listbox.VerticalScrollbar;
            _listbox.Rows = dialog.ListboxDef.Rows ?? _listbox.Rows;
            _listbox.Columns = dialog.ListboxDef.Columns ?? _listbox.Columns;
            _listbox.HorizontalStacking = dialog.ListboxDef.HorizontalStacking ?? _listbox.HorizontalStacking;
            _listbox.Selectable = dialog.ListboxDef.Selectable ?? _listbox.Selectable;
            _listbox.Type = dialog.ListboxDef.Type ?? _listbox.Type;
            _listbox.Looks = dialog.ListboxDef.Looks ?? _listbox.Looks;
            _listbox.Groups = dialog.ListboxDef.Groups ?? _listbox.Groups;
            // After the rows (setting them resets the selection); selects the row and scrolls it into view
            _listbox.SelectedId = dialog.ListboxDef.SelectedId ?? _listbox.SelectedId;

            innerLayout.Add(_listbox, layoutRow++, 1, new Padding(2, 2, 2, 2), stretch: true);
            _listbox.ItemSelected += ListboxOnItemSelected;
            _selectedIndex = _listbox.SelectedId;
        }

        if (dialog.TextBoxes is { Count: > 0 })
        {
            _textBoxes = new List<LabeledTextBox>();
            List<string> textBoxLabels;
            if (dialog.TextBoxes.Any(t => string.IsNullOrWhiteSpace(t.Description)) && 
                dialog.OptionsDef != null && dialog.OptionsDef.Texts.Count == dialog.TextBoxes.Count)
            {
                textBoxLabels = new List<string>(dialog.OptionsDef.Texts);
                dialog.OptionsDef = null;
            }
            else
            {
                textBoxLabels = dialog.TextBoxes.Select(t =>
                    DialogUtils.ReplacePlaceholders(t.Description, dialog.ReplaceStrings, dialog.ReplaceNumbers)).ToList();
            }

            var labelSize = (int)textBoxLabels.Max(l => TextManager.MeasureTextEx(host.ActiveInterface.Look.DefaultFont, l, 20, 1.0f).X) + 24;

            for (int i = 0; i < dialog.TextBoxes.Count; i++)
            {
                var labeledBox = new LabeledTextBox(this, dialog.TextBoxes[i], textBoxLabels[i], labelSize);
                labeledBox.Width = labeledBox.GetPreferredWidth();
                innerLayout.Add(labeledBox, layoutRow++, 1);
                _textBoxes.Add(labeledBox);
            }
        }

        if (dialog.OptionsDef is not null)
        {
            dialog.OptionsDef.ReplacedTexts = [];
            for (int i = 0; i < dialog.OptionsDef.Texts.Count; i++)
            {
                dialog.OptionsDef.ReplacedTexts.Add(DialogUtils.ReplacePlaceholders(
                    dialog.OptionsDef.Texts[i], dialog.ReplaceStrings, dialog.ReplaceNumbers));
            }
            _optionsPanel = new OptionsPanel(this);
            _optionsPanel.Texts = dialog.OptionsDef.ReplacedTexts;
            _optionsPanel.IsCheckbox = dialog.OptionsDef.IsCheckbox ?? _optionsPanel.IsCheckbox;
            _optionsPanel.CheckboxStates = dialog.OptionsDef.CheckboxStates ?? _optionsPanel.CheckboxStates;
            _optionsPanel.Columns = dialog.OptionsDef.Columns ?? _optionsPanel.Columns;
            _optionsPanel.MaxVisibleCols = dialog.OptionsDef.MaxVisibleCols ?? _optionsPanel.MaxVisibleCols;
            _optionsPanel.MaxVisibleRows = dialog.OptionsDef.MaxVisibleRows ?? _optionsPanel.MaxVisibleRows;
            _optionsPanel.SelectedId = dialog.OptionsDef.SelectedId ?? _optionsPanel.SelectedId;
            _optionsPanel.Icons = dialog.OptionsDef.Icons ?? _optionsPanel.Icons;
            _optionsPanel.Type = OptionsType.Default;

            innerLayout.Add(_optionsPanel, layoutRow++, 1, stretch: true);
        }

        _innerPanel = new TableLayoutPanel(this)
        {
            TableLayout = innerLayout
        };
        Controls.Add(_innerPanel);

        var menuBar = new ControlGroup(this);
        foreach (var button in dialog.Button)
        {
            var actionButton = new Button(this, button);

            actionButton.Click += OnActionButtonOnClick;
            menuBar.AddChild(actionButton);
        }

        Controls.Add(menuBar);
        SetButtons(menuBar);

        // Determine which control is focused at game start
        if (_optionsPanel != null)
        {
            Focused = _optionsPanel;
        }
        else if (_listbox != null)
        {
            Focused = _listbox;
        }
    }

    public override void OnKeyPress(KeyboardKey key)
    {
        switch (key)
        {
            case KeyboardKey.Enter or KeyboardKey.KpEnter when ButtonExists(Labels.Ok):
                _playButtonSound?.Invoke();
                CloseDialog(Labels.Ok);
                return;
            case KeyboardKey.Escape when ButtonExists(Labels.Cancel):
                _playButtonSound?.Invoke();
                CloseDialog(Labels.Cancel);
                return;
            // A dialog without a cancel button: Esc does what Enter does (the OK button, or the only button there is)
            case KeyboardKey.Escape when !ButtonExists(Labels.Cancel) && DefaultButtonText() is { } defaultButton:
                _playButtonSound?.Invoke();
                CloseDialog(defaultButton);
                return;
        }

        base.OnKeyPress(key);
    }

    /// <summary>
    /// The button that Esc presses when there is no Cancel: OK when there is one, otherwise the only button.
    /// Dialogs with several other buttons (e.g. choices) are left alone, as a guess could be a wrong decision.
    /// </summary>
    private string? DefaultButtonText()
    {
        if (ButtonExists(Labels.Ok)) return Labels.Ok;
        var texts = ButtonTexts();
        return texts.Count == 1 ? texts[0] : null;
    }

    private void OnActionButtonOnClick(object? sender, MouseEventArgs mouseEventArgs)
    {
        if (sender is not Button button) return;

        _playButtonSound?.Invoke();
        CloseDialog(button.Text);
    }

    private void ListboxOnItemSelected(object? sender, ListboxSelectionEventArgs e)
    {
        _selectedIndex = e.Index;
    }

    private void CloseDialog(string buttonText)
    {
        if (_optionsPanel != null)
        {
            _selectedIndex = _optionsPanel?.SelectedId ?? -1;
        }
        _handleButtonClick(buttonText, _selectedIndex, _optionsPanel?.CheckboxStates ?? [], FormatTextBoxReturn());
    }

    private IDictionary<string, string>? FormatTextBoxReturn()
    {
        return _textBoxes?.Select(box => new { box.Name, Value = box.Text })
            .ToDictionary(k => k.Name, v => v.Value);
    }

    private int GetInnerPanelWidthFromText(IList<LabelControl> labels, int popupboxWidth)
    {
        var centredTextMaxWidth = 0.0;
        var _labels = labels.Where(l => l != null).ToList();
        if (_labels.Count != 0)
            centredTextMaxWidth = (from label in _labels
                                   orderby label.TextSize.X descending
                                   select label).ToList().FirstOrDefault().TextSize.X;

        if (popupboxWidth != 0)
            return (int)Math.Ceiling(Math.Max(centredTextMaxWidth, 1.5 * popupboxWidth));
        else
            return (int)Math.Ceiling(Math.Max(centredTextMaxWidth, _active.DefaultDialogWidth));    // 660=440*1.5
    }
}