using System.Numerics;
using Model;
using Raylib_CSharp.Transformations;
using RaylibUI.BasicTypes;
using RaylibUI.BasicTypes.Controls;
using Button = RaylibUI.Controls.Button;

namespace RaylibUI;

public class DynamicSizingDialog : BaseDialog
{
    private readonly int _requestedWidth;

    private readonly HeaderLabel? _headerLabel;
    private TableLayoutPanel _innerPanel;
    private ImageBox? _image;
    private int _contentWidth;
    private int _maxHeight;

    /// <summary>
    /// Space the button row needs inside the inner panel (only when the interface keeps the buttons there, e.g. Test of Time)
    /// </summary>
    private int _buttonsInInnerPanelHeight;

    private ControlGroup? _buttons;

    private IUserInterface _active;

    protected DynamicSizingDialog(Main host, string title, int requestedWidth, Point? position = null) :
        base(host, position)
    {
        _active = host.ActiveInterface;

        _requestedWidth = requestedWidth;
        if (!string.IsNullOrEmpty(title))
        {
            _headerLabel = _active != null ?
                new HeaderLabel(this, _active.Look, title, fontSize: _active?.Look.HeaderLabelFontSizeNormal ?? 28) :
                new HeaderLabel(this, title, 28);
            Controls.Add(_headerLabel);
        }

        LayoutPadding = _active?.GetPadding(_headerLabel?.TextSize.Y ?? 0, true) ?? new Padding(28, 11, 11, 11);
    }


    /// <summary>
    /// Standard dialog layout: header on top, optional image left of the content table, buttons below.
    /// Width = max(header, image + max(table content, requested width)); buttons never widen the dialog.
    /// </summary>
    public override void Resize(int width, int height)
    {
        _innerPanel = Controls.OfType<TableLayoutPanel>().First();
        _innerPanel.MaxControlRows = 999;

        var unlimited = new Size(int.MaxValue, int.MaxValue);
        // The picture's margin is space around it, so the image slot is the picture plus its margin
        var imageMargin = _image?.Margin ?? Padding.None;
        var pictureWidth = _image?.GetPreferredWidth() ?? 0;
        var pictureHeight = _image?.GetPreferredHeight() ?? 0;
        var imageWidth = pictureWidth + imageMargin.Left + imageMargin.Right;
        var imageHeight = pictureHeight + imageMargin.Top + imageMargin.Bottom;
        var headerWidth = _headerLabel?.Measure(unlimited).Width ?? 0;
        var table = _innerPanel.Measure(unlimited);

        _contentWidth = Math.Max(headerWidth, imageWidth + Math.Max(table.Width, _requestedWidth));

        _image?.Arrange(new Rectangle(LayoutPadding.Left + imageMargin.Left, LayoutPadding.Top + imageMargin.Top,
            pictureWidth, pictureHeight));
        _innerPanel.Arrange(new Rectangle(LayoutPadding.Left + imageWidth, LayoutPadding.Top,
            _contentWidth - imageWidth, table.Height));

        // A stretched listbox may get taller when it gets wider, so use the arranged height
        _maxHeight = Math.Max(_innerPanel.Height, imageHeight);

        var menu = Controls.OfType<ControlGroup>().FirstOrDefault();
        if (menu is not null)
        {
            menu.Measure(new Size(_contentWidth, int.MaxValue));
            menu.Arrange(new Rectangle(LayoutPadding.Left, LayoutPadding.Top + _maxHeight + 3,
                _contentWidth, menu.DesiredSize.Height));

            // With the buttons in the outer panel the bottom padding has room for them, otherwise the dialog grows
            _buttonsInInnerPanelHeight = (_active?.IsButtonInOuterPanel ?? true) ? 0 : 3 + menu.DesiredSize.Height;
        }

        // Header spans the whole dialog width; its text is centered within it
        _headerLabel?.Arrange(new Rectangle(0, 0, Width, LayoutPadding.Top));

        SetLocation(width, Width, height, Height);
        BackgroundImage = ImageUtils.PaintDialogBase(_active, Width, Height, LayoutPadding, useInnerAlt: UseStatusPanelWallpaper);
    }

    public override int Width => _contentWidth + PaddingSide;
    public override int Height => _maxHeight + _buttonsInInnerPanelHeight + LayoutPadding.Top + LayoutPadding.Bottom;

    /// <summary>
    /// Image shown left of the content table.
    /// </summary>
    protected void SetImage(ImageBox image)
    {
        _image = image;
        Controls.Add(image);
    }


    /// <summary>
    /// Paint the inner area with the status panel's tiles.
    /// </summary>
    protected bool UseStatusPanelWallpaper { get; init; }

    protected void SetButtons(ControlGroup buttons)
    {
        _buttons = buttons;
    }

    protected IList<string> ButtonTexts()
    {
        return _buttons?.Controls?.OfType<Button>().Select(b => b.Text).ToList() ?? [];
    }

    protected bool ButtonExists(string text)
    {
        return _buttons?.Controls?.OfType<Button>().Any(b => b.Text == text) ?? false;
    }
}