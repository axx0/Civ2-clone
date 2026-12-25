using Civ2engine;
using Civ2engine.Enums;
using Civ2engine.Events;
using Model;
using RaylibUI.BasicTypes.Controls;
using System.Globalization;
using Model.Core;
using System.Numerics;
using Civ2engine.IO;
using Raylib_CSharp.Transformations;
using Raylib_CSharp.Textures;
using Raylib_CSharp.Rendering;
using Raylib_CSharp.Colors;
using Model.Controls;

namespace RaylibUI.RunGame.GameControls;

public class StatusPanel : BaseControl
{
    private readonly GameScreen _gameScreen;
    private readonly IGame _game;
    private readonly IUserInterface _active;
    private readonly HeaderLabel _headerLabel;
    private Texture2D? _backgroundImage;
    private Rectangle _infoPanelRect, _unitPanelRect;
    private Padding _padding;

    public StatusPanel(GameScreen gameScreen, IGame game) : base(gameScreen)
    {
        _gameScreen = gameScreen;
        _game = game;
        _active = gameScreen.MainWindow.ActiveInterface;

        _headerLabel = new HeaderLabel(gameScreen, _active.Look, Labels.For(LabelIndex.Status), fontSize: _active.Look.HeaderLabelFontSizeNormal);
        _padding = _active.GetPadding(_headerLabel.TextSize.Y, false);
        Click += OnClick;
    }

    public void Update()
    {
        var yOffset = 1;

        var populText = _game.GetPlayerCiv.Cities.Count == 0 ? "0 " + Labels.For(LabelIndex.People) : 
            _game.GetPlayerCiv.Cities.Sum(c=>c.GetPopulation()).ToString("###,###,###", 
            new NumberFormatInfo() { NumberDecimalSeparator = "," }) + " " + Labels.For(LabelIndex.People);
        
        var populLabel = new StatusLabel(_gameScreen, populText, alignment: HorizontalAlignment.Right);
        populLabel.Padding = new(0, 8, 0, 0);
        populLabel.Location = new(_infoPanelRect.X, _infoPanelRect.Y + yOffset);
        populLabel.Width = (int)_infoPanelRect.Width;
        populLabel.Height = populLabel.GetPreferredHeight();

        var labelHeight = 18;

        var yearLabel = new StatusLabel(_gameScreen, _game.Date.GameYearString(_game.TurnNumber));
        yearLabel.Padding = new(0, 8, 0, 0);
        yearLabel.Location = new(_infoPanelRect.X, _infoPanelRect.Y + yOffset + labelHeight);
        yearLabel.Width = (int)_infoPanelRect.Width;
        yearLabel.Height = yearLabel.GetPreferredHeight();

        var goldLabel = new StatusLabel(_gameScreen, $"{_game.GetPlayerCiv.Money} {Labels.For(LabelIndex.Gold)}  {_game.GetPlayerCiv.TaxRate / 10}.{_game.GetPlayerCiv.LuxRate / 10}.{_game.GetPlayerCiv.ScienceRate / 10}");
        goldLabel.Padding = new (0, 8, 0, 0);
        goldLabel.Location = new(_infoPanelRect.X, _infoPanelRect.Y + yOffset + 2 * labelHeight);
        goldLabel.Width = (int)_infoPanelRect.Width;
        goldLabel.Height = goldLabel.GetPreferredHeight();

        var turnsLabel = new StatusLabel(_gameScreen, $"{Labels.For(LabelIndex.Turn)} {_game.TurnNumber}", HorizontalAlignment.Right);
        turnsLabel.Padding = new (0, 8, 0, 0);
        turnsLabel.Location = new(_infoPanelRect.X, _infoPanelRect.Y + yOffset + 2 * labelHeight);
        turnsLabel.Width = (int)_infoPanelRect.Width;
        turnsLabel.Height = turnsLabel.GetPreferredHeight();

        // One of 4 icons for the progress of the current research (0...25%, 25...50%, 50...75%, 75...100%)
        var iconNo = 0;
        var playerCiv = _game.GetPlayerCiv;
        var scienceCost = Civ2engine.Advances.AdvanceFunctions.CalculateScienceCost(_game, playerCiv);
        if (scienceCost > 0)
        {
            iconNo = Math.Clamp(4 * playerCiv.Science / scienceCost, 0, 3);
        }

        var researchIconLoc = new Vector2(_infoPanelRect.X + 119, _infoPanelRect.Y + 20);
        if (_gameScreen.ToTPanelLayout)
            researchIconLoc = new Vector2(_infoPanelRect.X + 7, _infoPanelRect.Y + 72);
        var researchIcon = new TextureDisplay(_gameScreen, TextureCache.GetImage(_active.PicSources["researchProgress"][iconNo]), researchIconLoc, scale: 1.5f);

        Controls = [_headerLabel, populLabel, yearLabel, goldLabel, turnsLabel, researchIcon];

        // TODO: find out when global warming icon is shown (it's based on no of skull icons on map)
        if (true)
        {
            iconNo = 0;
            var warmingIconLoc = new Vector2(researchIconLoc.X + 31, researchIconLoc.Y);
            var warmingIcon = new TextureDisplay(_gameScreen, TextureCache.GetImage(_active.PicSources["globalWarming"][iconNo]), warmingIconLoc, scale: 1.5f);
            Controls.Add(warmingIcon);
        }

        if (_game.GetPlayerCiv == _game.GetActiveCiv)
        {
            foreach (var c in _gameScreen.ActiveMode.GetSidePanelContents(_unitPanelRect))
            {
                Controls.Add(c);
            }
        }

        // Clicks go to the control under the mouse, so the panel's own click never sees clicks on its contents.
        // Pass them on so clicking anywhere in the panel switches the mode. (-= first: never subscribe twice.)
        foreach (var c in Controls)
        {
            if (c is BaseControl control)
            {
                control.Click -= OnClick;
                control.Click += OnClick;
            }
        }
    }

    private void OnClick(object? sender, MouseEventArgs e)
    {
        _gameScreen.ActiveMode.PanelClick();
    }

    public override void OnResize()
    {
        _headerLabel.Visible = !_gameScreen.ToTPanelLayout;

        if (_gameScreen.ToTPanelLayout)
        {
            _padding = _active.GetPadding(0, false);

        }
        else
        {
            _padding = _active.GetPadding(_headerLabel.TextSize.Y, false);
            _headerLabel.Location = new(0, 0);
            _headerLabel.Width = Width;
            _headerLabel.Height = _padding.Top;
        }

        _backgroundImage = ImageUtils.PaintDialogBase(_active, Width, Height, _padding, statusPanel: true, ToTStatusPanelLayout: _gameScreen.ToTPanelLayout);

        if (_gameScreen.ToTPanelLayout)
        {
            _infoPanelRect = new Rectangle(_padding.Left, _padding.Top, 0.25f * Width - 1 - _padding.Left - _padding.Right, Height - _padding.Top - _padding.Bottom);
            _unitPanelRect = new Rectangle(_padding.Left + 0.25f * Width - 15, _padding.Top, 0.75f * Width + 14 - _padding.Left - _padding.Right, Height - _padding.Top - _padding.Bottom);
        }
        else
        {
            _infoPanelRect = new Rectangle(_padding.Left, _padding.Top, Width - _padding.Left - _padding.Right, 60);
            _unitPanelRect = new Rectangle(_padding.Left, _padding.Top + 68, Width - _padding.Left - _padding.Right, Height - 68 - _padding.Top - _padding.Bottom);
        }

        base.OnResize();
        Update();
    }

    public override void Draw(bool pulse)
    {
        Graphics.DrawRectangle((int)Location.X, (int)Location.Y, Width, Height, Color.Black);
        Graphics.DrawTexture(_backgroundImage.Value,(int)Location.X, (int)Location.Y, Color.White);

        base.Draw(pulse);

        // Active civ indicator
        Graphics.DrawRectangleRec(new Rectangle(Location.X + _unitPanelRect.X + _unitPanelRect.Width - 8,
                Location.Y + _unitPanelRect.Y + _unitPanelRect.Height - 6, 8, 6),
            _active.PlayerColours[_game.GetActiveCiv.Id].LightColour);
    }
}