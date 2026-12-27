using Civ2engine;
using Model;
using Model.Controls;
using Model.Interface;
using Raylib_CSharp.Colors;
using Raylib_CSharp.Fonts;
using Raylib_CSharp.Rendering;
using Raylib_CSharp.Textures;
using Raylib_CSharp.Transformations;
using RaylibUI.Properties;
using System.Numerics;

namespace RaylibUI.RunGame.GameControls.CityControls;

public class ResourceProductionBar : BaseControl
{
    private readonly CityWindow _cityWindow;
    private readonly ResourceArea _resource;
    private int _spacing;
    private List<ProdSection> _sections;
    private int _iconWidth;
    private IUserInterface _active;
    private const float LeftTextX = 203;
    private const float RightTextX = 427;

    public ResourceProductionBar(CityWindow cityWindow, ResourceArea resource) : base(cityWindow)
    {
        _cityWindow = cityWindow;
        _resource = resource;
        _active = cityWindow.MainWindow.ActiveInterface;
        _cityWindow.ResourceProductionChanged += (_, _) => CalculateContents();
        Controls = [];
    }

    public override void OnResize()
    {
        _cityWindow.Place(this, _resource.Bounds);
        base.OnResize();
        CalculateContents();
    }

    private void CalculateContents()
    {
        var sections = new List<ProdSection>();
        if (_resource is ConsumableResourceArea consumableResource)
        {
            var resourceImage =
                _cityWindow.CurrentGameScreen.Main.ActiveInterface.ResourceImages.First(i => i.Name == consumableResource.Name);

            var mainImage = TextureCache.GetImage(resourceImage.LargeImage);
            var lossImage = TextureCache.GetImage(resourceImage.LossImage);
            
            var values = _cityWindow.City.GetConsumableResourceValues(consumableResource.Name);
             _iconWidth = mainImage.Width;

            sections.Add(
                new ProdSection(label: consumableResource.GetDisplayDetails(values.Consumption, OutputType.Consumption), value: values.Consumption, color: consumableResource.GetColor(OutputType.Consumption),
                    icon: mainImage));

            if (values.Loss != 0 || consumableResource.NoSurplus)
            {
                sections.Add(
                    new ProdSection(label: consumableResource.GetDisplayDetails(values.Loss, OutputType.Loss), value: Math.Abs(values.Loss), color: consumableResource.GetColor(OutputType.Loss), shadow: consumableResource.GetShadow(OutputType.Loss), icon: lossImage));
            }

            if (values.Surplus > 0 || (values.Loss == 0 && !consumableResource.NoSurplus))
            {
                // Capitalization turns the shields into gold
                var surplusImage = consumableResource.Name == "Shields" && _cityWindow.City.IsCapitalizing() &&
                                   _active.PicSources.TryGetValue("gold,large", out var goldIcons)
                    ? TextureCache.GetImage(goldIcons[0])
                    : mainImage;
                sections.Add(new ProdSection(label: consumableResource.GetDisplayDetails(values.Surplus, OutputType.Surplus), value: values.Surplus, color: consumableResource.GetColor(OutputType.Surplus),
                    icon: surplusImage));
            }
        }else if (_resource is SharedResourceArea sharedResourceArea)
        {
            foreach (var resource in sharedResourceArea.Resources)
            {
                var value = _cityWindow.City.GetResourceValues(resource.Name);
                sections.Add(new ProdSection(label: resource.GetResourceLabel(value, _cityWindow.City), color: resource.Tint,
                    value: value,
                    icon: TextureCache.GetImage(resource.Icon)));
            }

            _iconWidth = sections[0].Icon.Width;
        }
        else
        {
            throw new NotImplementedException("Unknown area type " + _resource.GetType());
        }

        // Icons are packed closer together as a row gets more icons: min(15, 210 / count) pixels apart
        var iconCount = sections.Sum(s => s.Value);
        _spacing = Math.Min(15, 210 / Math.Max(1, iconCount));

        _sections = sections;
    }

    private static void DrawLabel(ProdSection section, Vector2 position, Font font, int size, float offset)
    {
        Graphics.DrawTextEx(font, section.Label, position + new Vector2(offset), size, 1, section.Shadow);
        Graphics.DrawTextEx(font, section.Label, position, size, 1, section.Tint);
    }

    private float RowX(float cityX) =>
        Bounds.X + _cityWindow.ScaledBox(new Rectangle(cityX, 0, 0, 0)).X - _cityWindow.ScaledBox(_resource.Bounds).X;

    /// <summary>
    /// Draws the icons of one section, starting at start and moving by step for each icon.
    /// </summary>
    private void DrawIcons(ProdSection section, Vector2 start, float step, float scale)
    {
        for (int i = 0; i < section.Value; i++)
        {
            Graphics.DrawTextureEx(section.Icon, start, 0, scale, Color.White);
            start.X += step;
        }
    }

    public override void Draw(bool pulse)
    {
        base.Draw(pulse);

        var font = _active.Look.CityWindowFont;
        var size = _cityWindow.ScaledFontSize;
        var scale = _cityWindow.Scale;
        var spacing = _spacing * scale;
        var iconSize = _iconWidth * scale;
        var iconY = Bounds.Y + scale;

        var textDim = TextManager.MeasureTextEx(font, _sections[0].Label, size, 1);
        var raise = _resource is ConsumableResourceArea ? scale : 0;
        var labely = Bounds.Y + (_resource.LabelBelow ? Bounds.Height : 1 - textDim.Y) - raise;

        // Left group
        var leftX = RowX(LeftTextX) + scale;
        DrawLabel(_sections[0], new Vector2(leftX, labely), font, size, scale);
        DrawIcons(_sections[0], new Vector2(leftX + scale, iconY), spacing, scale);

        var final = 1;
        if (_sections.Count == 3)
        {
            // Middle group
            var iconCount = _sections.Sum(s => s.Value);
            var groupsWidth = iconCount * spacing + 2 * iconSize;
            var midX = Bounds.X + (Width - groupsWidth) / 2 + _sections[0].Value * spacing;
            var midText = _sections[1].Label;
            var midSize = TextManager.MeasureTextEx(font, midText, size, 1);
            DrawLabel(_sections[1], new Vector2(Bounds.X + Width / 2f - midSize.X / 2, labely), font, size, scale);
            DrawIcons(_sections[1], new Vector2(midX, iconY), spacing, scale);

            final = 2;
        }

        // Right group
        var rightX = RowX(RightTextX);
        var finalText = _sections[final].Label;
        var finalSize = TextManager.MeasureTextEx(font, finalText, size, 1);
        DrawLabel(_sections[final], new Vector2(rightX - finalSize.X - scale, labely), font, size, scale);
        var finalCount = _sections[final].Value;
        var firstIconX = rightX - iconSize - Math.Max(0, finalCount - 1) * spacing;
        DrawIcons(_sections[final], new Vector2(firstIconX, iconY), spacing, scale);
    }
}

internal class ProdSection
{
    public ProdSection(string label, int value, Texture2D icon, Color? color = null, Color? shadow = null)
    {
        Label = label;
        Value = value;
        Icon = icon;
        Tint = color ?? Color.White;
        Shadow = shadow ?? Color.Black;
    }

    public string Label { get; init; }
    public int Value { get; init; }
    public Texture2D Icon { get; init; }
    public Color Tint { get; init; }
    public Color Shadow { get; init; }
}