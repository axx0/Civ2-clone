using Civ2engine;
using Civ2engine.Production;
using Model;
using Model.Controls;
using Model.Core;
using Raylib_CSharp.Colors;
using Raylib_CSharp.Rendering;
using Raylib_CSharp.Textures;
using RaylibUI.BasicTypes.Controls;
using System.Numerics;
using Civ2engine.IO;
using Model.Core.Cities;
using Model.Constants;
using Model.Core.Production;

namespace RaylibUI.RunGame.GameControls.CityControls;

public class ProductionBox : BaseControl
{
    private readonly CityWindow _cityWindow;
    private readonly Texture2D _shieldIcon;
    private readonly IUserInterface _active;
    private int _totalCost;
    private readonly int _shieldBoxRows;
    private readonly Color _pen1, _pen2;
    private readonly LabelControl _label;
    private readonly ShieldProduction _properties;
    private readonly CityButton _buyButton, _changeButton;
    private float _shieldWidth, _shieldHeight;
    private readonly City _city;
    private IList<IProductionOrder> _canProduce;
    private readonly ImageBox _icon;

    // Production as it was when the window opened. Switching back to its category restores this progress.
    private IProductionOrder _windowOriginalItem;
    private int _windowOriginalProgress;

    private enum ShieldCategory { Unit, Improvement, Wonder, SpacePart }

    public ProductionBox(CityWindow cityWindow) : base(cityWindow, eventTransparent: false)
    {
        _pen1 = new Color(83, 103, 191, 255);
        _pen2 = new Color(0, 0, 95, 255);
        _shieldBoxRows = cityWindow.CurrentGameScreen.Game.Rules.Cosmic.RowsShieldBox;
        _cityWindow = cityWindow;
        _city = cityWindow.City;
        _windowOriginalItem = _city.ItemInProduction;
        _windowOriginalProgress = _city.ShieldsProgress;
        _canProduce = ProductionPossibilities.GetAllowedProductionOrders(_city);
        _active = cityWindow.MainWindow.ActiveInterface;
        _properties = _cityWindow.CityWindowProps.Production;
        _shieldIcon = TextureCache.GetImage(_active.ResourceImages
            .First(r => r.Name == "Shields")
            .LargeImage);

        _label = new CityLabel(_cityWindow, _cityWindow.CityWindowProps.Labels["ItemInProduction"]);

        _buyButton = new CityButton(cityWindow, "Buy");
        _buyButton.Click += (_, _) => BuyClicked();
        _changeButton = new CityButton(cityWindow, "Change");
        _changeButton.Click += (_, _) =>
        {
            // The city may have built or sold something since the window opened
            _canProduce = ProductionPossibilities.GetAllowedProductionOrders(_city);
            cityWindow.CurrentGameScreen.ShowPopup(
                "PRODUCTION", handleButtonClick: BuildDialogClosed, replaceStrings: [_city.Name], listBox: new ListboxDefinition
                {
                    Type = ListboxType.Default,
                    Rows = 13,
                    Groups = _canProduce.Select((p, ind) => p.GetBuildListEntry(_active, _city, ind, _shieldBoxRows, ProgressAfterSwitch(p))).ToList(),
                    SelectedId = _canProduce.IndexOf(_city.ItemInProduction)
                },
                extraButtons: cityWindow.CurrentGameScreen.Game.Options.CheatMenu ? [Labels.For(LabelIndex.Cheat)] : null);
        };

        _icon = new ImageBox(_cityWindow, _city.ItemInProduction.GetIcon(_active));
        Controls = [_label, _icon, _buyButton, _changeButton];

        ChangeProductionDisplay();
    }

    public override void OnResize()
    {
        _cityWindow.Place(this, _properties.Box);
        base.OnResize();

        _shieldWidth = _shieldIcon.Width * _cityWindow.Scale;
        _shieldHeight = _shieldIcon.Height * _cityWindow.Scale;

        if (_city.ItemInProduction.Type == ItemType.Unit)
        {
            _label.Visible = false;
            _icon.Scale = ImageUtils.ZoomScale(-1 + (int)(4 * (_cityWindow.Scale - 1)));
            _icon.Location = new(_properties.IconLocation.X * _cityWindow.Scale - _icon.Width / 2, 0);
        }
        else
        {
            _label.Visible = true;
            _label.Text = _city.ItemInProduction.Title;
            _icon.Scale = _cityWindow.Scale;
            _icon.Location = new(_properties.IconLocation.X * _cityWindow.Scale - _icon.Width / 2, 
                _properties.IconLocation.Y * _cityWindow.Scale);
        }

        foreach (var child in Controls)
        {
            child.OnResize();
        }
    }

    private void BuyClicked()
    {
        // Nothing to buy: Capitalization is never built
        if (_city.IsCapitalizing()) return;

        var item = _city.ItemInProduction;
        var rows = _cityWindow.CurrentGameScreen.Game.Rules.Cosmic.RowsShieldBox;
        var totalShields = item.Cost * rows;
        var remaining = Math.Max(0, totalShields - _city.ShieldsProgress);

        var screen = _cityWindow.CurrentGameScreen;
        var treasury = _city.Owner.Money;
        var cost = GetBuyCost(item, remaining, _city.ShieldsProgress);
        var title = item.Title;
        var image = BuyDialogImage(item);

        if (_city.CivilDisorder)
        {
            screen.ShowPopup("COMPLETE2", replaceStrings: [title], replaceNumbers: [cost, treasury], dialogImage: image);
            return;
        }

        if (remaining == 0 || cost > treasury)
        {
            screen.ShowPopup("COMPLETE0", replaceStrings: [title], replaceNumbers: [cost, treasury], dialogImage: image);
            return;
        }

        screen.ShowPopup("COMPLETE1", replaceStrings: [title], replaceNumbers: [cost, treasury], dialogImage: image,
            selectedOption: 1,
            handleButtonClick: (button, index, _, _) =>
            {
                if (button == Labels.Ok && index == 0)
                {
                    Purchase(totalShields, cost);
                }
            });
    }

    private IList<DialogImage> BuyDialogImage(IProductionOrder item)
    {
        if (item is UnitProductionOrder unit)
        {
            return [new DialogUnitType(unit.UnitDefinition) { Scale = 2, ShowShield = false }];
        }

        var icon = item.GetIcon(_active);
        return icon == null ? [] : [new DialogSourceImage(icon) { Scale = 2 }];
    }

    private void Purchase(int totalShields, int cost)
    {
        // The city or treasury may have changed while the popup was open
        if (_city.ShieldsProgress >= totalShields || _city.Owner.Money < cost)
        {
            return;
        }

        _city.Owner.Money -= cost;
        _cityWindow.CurrentGameScreen.Sounds.Play(SoundEvents.Purchase);
        // Completion itself happens in the next turn change (GameTurn), like normal production
        _city.ShieldsProgress = totalShields;
        // A purchase is the new baseline: switching back later restores this, not the earlier progress
        _windowOriginalItem = _city.ItemInProduction;
        _windowOriginalProgress = totalShields;
        _cityWindow.RefreshHeader();
        _cityWindow.CurrentGameScreen.StatusPanel.Update();
    }

    // Space parts (SS Structural, SS Component, SS Module): their Improvement.Type in RULES.TXT @IMPROVE
    private static readonly int[] SpaceParts = [35, 36, 37];

    /// <summary>
    /// Gold needed to finish an item with <paramref name="remainingShields"/> shields still missing.
    /// Units: 2r + r²/20. Improvements: 2r. Wonders and space parts: 4r.
    /// The price doubles when nothing is in stock yet.
    /// </summary>
    public static int GetBuyCost(IProductionOrder item, int remainingShields, int shieldsInStock)
    {
        var r = remainingShields;
        int cost;
        if (item.Type == ItemType.Unit)
        {
            cost = 2 * r + r * r / 20;
        }
        else if (IsWonderOrSpacePart(item))
        {
            cost = 4 * r;
        }
        else
        {
            cost = 2 * r;
        }

        if (shieldsInStock == 0)
        {
            cost *= 2;
        }
        return cost;
    }

    private static bool IsWonderOrSpacePart(IProductionOrder item)
    {
        return item is BuildingProductionOrder { Improvement: var improvement } &&
               (improvement.IsWonder || SpaceParts.Contains(improvement.Type));
    }

    private void ChangeProductionDisplay()
    {
        _icon.Image = [_city.ItemInProduction.GetIcon(_active)];

        OnResize();
        // The resources box shows gold instead of shields with Capitalization
        _cityWindow.UpdateProduction();

        if (_properties.Type == "Box")
        {
            UpdateData(_city.ItemInProduction);
        }
    }

    private void BuildDialogClosed(string button, int selectedIndex, IList<bool>? chx, IDictionary<string, string>? txt)
    {
        if (button == Labels.For(LabelIndex.Cheat))
        {
            if (selectedIndex >= 0 && selectedIndex < _canProduce.Count)
            {
                CheatBuild(_canProduce[selectedIndex]);
            }
            return;
        }

        if (button == Labels.Ok && selectedIndex != -1 && _city.ItemInProduction != _canProduce[selectedIndex])
        {
            var newItem = _canProduce[selectedIndex];
            if (ProductionPenaltyWarningNeeded(newItem))
            {
                ShowProductionPenaltyWarning(newItem);
                return;
            }

            ChangeProduction(newItem);
            ChangeProductionDisplay();
        }
    }

    // From DEBUG.TXT (@FREEBIE) of the original game, it isn't in game.txt or labels.txt
    private const string CheatBuiltText = ">Pouf!< Construction complete.";

    /// <summary>
    /// Cheat mode: builds the item at once. The city's production and shields stay as they were.
    /// </summary>
    private void CheatBuild(IProductionOrder item)
    {
        var screen = _cityWindow.CurrentGameScreen;
        if (!item.CompleteProduction(_city, screen.Game.Rules))
        {
            return;
        }

        if (item is BuildingProductionOrder { Improvement.IsWonder: true } wonderOrder)
        {
            // What a wonder changes elsewhere (other cities, units, the map, advances) happens as with a finished production
            var game = (Game)screen.Game;
            foreach (var city in game.AllCities.ToList())
            {
                city.CalculateOutput(city.Owner.Government, game);
            }

            game.WonderCompleted(game.Players[_city.Owner.Id], _city, wonderOrder.Improvement);
        }

        _cityWindow.Controls.OfType<ImprovementsBox>().FirstOrDefault()?.Refresh();
        _cityWindow.Controls.OfType<CityInfoArea>().FirstOrDefault()?.RefreshUnits();
        _cityWindow.UpdateProduction();
        _cityWindow.RefreshHeader();
        screen.StatusPanel.Update();

        var elements = new DialogElements(new PopupBox
        {
            Title = " ",
            Width = 443,
            Text = [CheatBuiltText],
            LineStyles = [TextStyles.Left],
            Button = [Labels.Ok]
        });
        CivDialog? dialog = null;
        dialog = new CivDialog(screen.Main, elements, (_, _, _, _) => screen.CloseDialog(dialog));
        screen.ShowDialog(dialog, stack: true);
    }

    /// <summary>
    /// True when switching to <paramref name="newItem"/> costs a penalty that changes the stored shields,
    /// and the player has the change-of-production warning turned on.
    /// </summary>
    private bool ProductionPenaltyWarningNeeded(IProductionOrder newItem)
    {
        if (!_cityWindow.CurrentGameScreen.Game.Options.WarnChangProductWillCostShields)
        {
            return false;
        }

        // Choosing Capitalization keeps the shields
        if (IsCapitalization(newItem)) return false;

        var newCategory = CategoryOf(newItem);
        var penaltyApplies = newCategory != CategoryOf(_city.ItemInProduction) &&
                             newCategory != CategoryOf(_windowOriginalItem);

        return penaltyApplies && ProgressAfterSwitch(newItem) != _city.ShieldsProgress;
    }

    // Production penalty warning
    private void ShowProductionPenaltyWarning(IProductionOrder newItem)
    {
        var screen = _cityWindow.CurrentGameScreen;
        var penalty = screen.Game.Rules.Cosmic.ShieldPenaltyTypeChange;

        screen.ShowPopup("PRODCHANGE", replaceStrings: [_city.ItemInProduction.Title, newItem.Title],
            replaceNumbers: [penalty], selectedOption: 1,
            handleButtonClick: (button, index, _, _) =>
            {
                if (button == Labels.Ok && index == 1)
                {
                    ChangeProduction(newItem);
                    ChangeProductionDisplay();
                }
            });
    }

    /// <summary>
    /// Switching category halves the stored progress (cosmic ShieldPenaltyTypeChange, rounded up).
    /// Switching back to the category the window opened with restores the original progress.
    /// Switching within a category costs nothing.
    /// </summary>
    private void ChangeProduction(IProductionOrder newItem)
    {
        _city.ShieldsProgress = ProgressAfterSwitch(newItem);
        _city.ItemInProduction = newItem;
    }

    /// <summary>
    /// Shields in stock once <paramref name="newItem"/> is chosen. Used by both the switch and the build list preview.
    /// </summary>
    private int ProgressAfterSwitch(IProductionOrder newItem)
    {
        if (IsCapitalization(newItem))
        {
            return _city.ShieldsProgress;
        }

        var newCategory = CategoryOf(newItem);
        var currentCategory = CategoryOf(_city.ItemInProduction);
        var originalCategory = CategoryOf(_windowOriginalItem);

        if (newCategory == currentCategory)
        {
            return _city.ShieldsProgress;
        }

        if (newCategory == originalCategory)
        {
            return _windowOriginalProgress;
        }

        var penalty = _cityWindow.CurrentGameScreen.Game.Rules.Cosmic.ShieldPenaltyTypeChange;
        return (_city.ShieldsProgress * (100 - penalty) + 99) / 100;
    }

    private static bool IsCapitalization(IProductionOrder item) =>
        item is BuildingProductionOrder { Improvement: var improvement } && improvement.Effects.ContainsKey(Effects.ShieldsToGold);

    private static ShieldCategory CategoryOf(IProductionOrder item)
    {
        if (item.Type == ItemType.Unit)
        {
            return ShieldCategory.Unit;
        }

        if (item is BuildingProductionOrder { Improvement: var improvement })
        {
            if (SpaceParts.Contains(improvement.Type))
            {
                return ShieldCategory.SpacePart;
            }

            if (improvement.IsWonder)
            {
                return ShieldCategory.Wonder;
            }
        }

        return ShieldCategory.Improvement;
    }

    public override void Draw(bool pulse)
    {
        base.Draw(pulse);

        //Graphics.DrawRectangleLinesEx(Bounds, 1f, Color.Yellow);

        var scale = _cityWindow.Scale;

        int lines = (int)((Height - 48 * scale) / _shieldHeight);
        int requiredLines = _city.ItemInProduction.Cost;
        int shieldsPerRow = _shieldBoxRows;
        if (lines > requiredLines)
        {
            lines = requiredLines;
        }
        else
        {
            shieldsPerRow = (int)Math.Ceiling(_totalCost / (decimal)lines);
        }

        var posX = Bounds.X + 5 * scale;
        var posY = Bounds.Y + 42 * scale;

        var drawWidth = Width - 42 * scale;
        var spacing = (int)_shieldWidth;
        var requiredWidth = shieldsPerRow * spacing;

        Graphics.DrawLineEx(new Vector2(posX, posY), new Vector2(posX + Width - 15 * scale, posY), 1f, _pen1);
        // 2nd horizontal line
        var lineHeight = 6 * scale + lines * _shieldHeight;
        posY = Bounds.Y + 42 * scale + lineHeight;
        Graphics.DrawLineEx(new Vector2(posX, posY), new Vector2(posX + Width - 15 * scale, posY), 1f, _pen2);
        // 1st vertical line
        posY = Bounds.Y + 42 * scale;
        Graphics.DrawLineEx(new Vector2(posX, posY), new Vector2(posX, posY + lineHeight), 1f, _pen1);

        // 2nd vertical line
        Graphics.DrawLineEx(new Vector2(posX + Width - 15 * scale, posY), new Vector2(posX + Width - 15 * scale, posY + lineHeight), 1f, _pen2);

        if (requiredWidth < drawWidth)
        {
            posX += (drawWidth - requiredWidth) / 2f;
        }
        else
        {
            spacing = (int)(drawWidth - _shieldWidth) / shieldsPerRow;
        }
        // The shields stored stay (and come back when something else is chosen) but are not shown with Capitalization
        var shields = _city.IsCapitalizing() ? 0 : _city.ShieldsProgress;
        int count = 0;
        posX += 3 * scale;
        for (int row = 0; row < 10 && count < shields; row++)
        {
            for (int col = 0; col < shieldsPerRow && count < shields; col++)
            {
                Graphics.DrawTextureEx(_shieldIcon, 
                    new Vector2((int)posX + spacing * col, (int)(Bounds.Y + 45 * scale + _shieldHeight * row)),
                    0f, scale, Color.White);
                count++;
            }
        }
    }

    public void UpdateData(IProductionOrder itemInProduction)
    {
        _totalCost = itemInProduction.Cost * _shieldBoxRows;
    }
}