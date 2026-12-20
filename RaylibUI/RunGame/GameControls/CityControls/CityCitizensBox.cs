using System.Numerics;
using Civ2engine;
using Model;
using Model.Controls;
using Model.Core.Cities;
using Raylib_CSharp.Colors;
using Raylib_CSharp.Rendering;
using RaylibUtils;

namespace RaylibUI.RunGame.GameControls.CityControls;

/// <summary>
/// The row of citizens of a city. The icons are drawn here directly: happy, content, unhappy and angry
/// workers first, then the specialists, whose icon can be clicked to change what they do.
/// </summary>
public class CityCitizensBox : BaseControl
{
    /// <summary>Distance from the start of one icon to the start of the next, until the box gets too full</summary>
    private const int MaxIconSpacing = 28;

    // Icons of the "people" picture set, per epoch 11 of them: happy 0-1, content 2-3, unhappy 4-5, angry 6-7,
    // entertainer 8, taxman 9, scientist 10
    private const int IconsPerEpoch = 11;
    private const int FirstSpecialistIcon = 8;

    private readonly CityWindow _cityWindow;
    private readonly CityWindowLayout _props;
    private readonly IUserInterface _active;
    private readonly City _city;
    private readonly int _epoch;

    private int _specialistsStart;
    private int[] _citizenIcon = [];
    private float _spacing;

    public CityCitizensBox(CityWindow cityWindow) : base(cityWindow)
    {
        _cityWindow = cityWindow;
        _city = _cityWindow.City;
        _active = cityWindow.MainWindow.ActiveInterface;
        _props = _cityWindow.CityWindowProps;
        _epoch = _city.Owner.Epoch;

        // Whatever changes the city's output (worked tiles, buildings, specialists) can change the moods
        _cityWindow.ResourceProductionChanged += (_, _) => Refresh();
    }

    public override void OnResize()
    {
        _cityWindow.Place(this, _props.CitizensBox);
        base.OnResize();

        var iconWidth = Images.GetImageWidth(_active.PicSources["people"][0], _active);
        _spacing = _city.Size > 1
            ? Math.Min(MaxIconSpacing, ((int)_props.CitizensBox.Width - 4 - iconWidth) / (float)(_city.Size - 1))
            : MaxIconSpacing;

        Refresh();
    }

    /// <summary>
    /// Works out which icon each citizen gets. The moods are worked out here, not stored,
    /// so they are always right for what the window shows.
    /// </summary>
    private void Refresh()
    {
        var moods = _city.GetMoods(_cityWindow.CurrentGameScreen.Game);
        var specialists = _city.GetSpecialists();

        _specialistsStart = _city.Size - specialists.Count;
        _citizenIcon = new int[_city.Size];

        // Happy, content, unhappy, angry: the first icon of each pair
        var moodIcons = new[] { 0, 2, 4, 6 };
        var moodCounts = new[] { moods.Happy, moods.Content, moods.Unhappy, moods.Angry };
        var mood = 0;
        var shown = 0;
        for (var i = 0; i < _city.Size; i++)
        {
            if (i >= _specialistsStart)
            {
                _citizenIcon[i] = FirstSpecialistIcon + (int)specialists[i - _specialistsStart] - 1;
                continue;
            }

            while (mood < moodCounts.Length - 1 && shown >= moodCounts[mood])
            {
                mood++;
                shown = 0;
            }

            shown++;
            _citizenIcon[i] = moodIcons[mood] + i % 2; // alternate men and women
        }
    }

    public override void Draw(bool pulse)
    {
        base.Draw(pulse);

        var scale = _cityWindow.Scale;
        for (var i = 0; i < _citizenIcon.Length; i++)
        {
            var texture = TextureCache.GetImage(_active.PicSources["people"][_citizenIcon[i] + IconsPerEpoch * _epoch]);
            Graphics.DrawTextureEx(texture,
                new Vector2(Bounds.X + (2 + i * _spacing) * scale, Bounds.Y + 7 * scale),
                0f, scale, Color.White);
        }
    }

    public override void OnClick(MouseEventArgs e)
    {
        base.OnClick(e);

        var index = IconAt(e.Location);
        if (index < _specialistsStart) return;

        // The specialists are the last citizens of the row
        _city.CycleSpecialist(index - _specialistsStart);
        _cityWindow.UpdateProduction();
    }

    /// <summary>
    /// The icon under a position of the box. Icons overlap when the box is full, and the later one is drawn on top.
    /// </summary>
    private int IconAt(Vector2 position)
    {
        var scale = _cityWindow.Scale;
        var texture = TextureCache.GetImage(_active.PicSources["people"][_epoch * IconsPerEpoch]);
        for (var i = _citizenIcon.Length - 1; i >= 0; i--)
        {
            var left = (2 + i * _spacing) * scale;
            var top = 7 * scale;
            if (position.X >= left && position.X < left + texture.Width * scale &&
                position.Y >= top && position.Y < top + texture.Height * scale)
            {
                return i;
            }
        }

        return -1;
    }
}
