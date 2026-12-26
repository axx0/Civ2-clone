using Civ2engine;
using Model.Images;
using Model.ImageSets;
using Model.InterfaceActions;
using Raylib_CSharp.Images;
using Raylib_CSharp.Textures;
using Model.Core;
using Model.Core.Advances;
using Raylib_CSharp.Transformations;
using Model.Controls;
using Model.Controls.Civilopedia;
using Model.Core.Cities;
using Model.Core.GameRules;

namespace Model;

public interface IUserInterface
{
    bool CanDisplay(string? title);
    InterfaceStyle Look { get; }
    string Title { get; }
    void Initialize();
    IInterfaceAction ProcessDialog(string dialogName, DialogResult dialogResult);
    IInterfaceAction GetInitialAction();
    
    IImageSource? ScenTitleImage { get; set; }
    int GetCityStyleIndexFromEpoch(int cityStyle, int epoch);
    int GetCityIndexForStyle(int cityStyleIndex, City city, int citySize);
    void LoadPlayerColours();

    Padding GetPadding(float headerLabelHeight, bool footer);

    List<TerrainSet> TileSets { get; }
    
    CityImageSet CityImages { get; }
    
    UnitSet UnitImages { get; }

    PlayerColour[] PlayerColours { get; }
    
    int ExpectedMaps { get; set; }

    CommonMapImageSet MapImages { get; }
    int DefaultDialogWidth { get; }
    bool IsButtonInOuterPanel { get; }
    Padding DialogPadding { get; }
    IList<DropdownMenuContents> ConfigureGameCommands(IList<IGameCommand> commands);
    
    CityWindowLayout GetCityWindowDefinition();
    ListboxLooks GetListboxLooks(ListboxType? type);
    OptionsLooks GetOptionsLooks(OptionsType? type);

    List<CityViewTiles> GetCityViewTiles();
    List<BinaryStorage> GetCityViewAltTiles();

    Dictionary<string, IImageSource[]> PicSources { get; }
    IList<ResourceImage> ResourceImages { get; }
    PopupBox? GetDialog(string dialogName);

    /// <summary>
    /// Name of the popup in Game.txt whose lines are the texts of the Graphic Options checkboxes
    /// </summary>
    string GraphicOptionsPopup { get; }

    /// <summary>
    /// Which setting each checkbox of the Graphic Options dialog controls, in the order of the texts
    /// </summary>
    IList<GraphicOption> GraphicOptionSettings { get; }

    UnitShield UnitShield(int unitType);
    void DrawBorderWallpaper(Wallpaper wallpaper, ref Image destination, int height, int width, Padding padding, bool statusPanel);
    void DrawBorderLines(ref Image destination, int height, int width, Padding padding, bool statusPanel);
    void DrawButton(Texture2D texture, Rectangle bounds);

    IList<Ruleset> FindRuleSets(string[] searchPaths);
    
    IMain MainApp { get; }
    int InterfaceIndex { get; set; }
    IInterfaceAction HandleLoadGame(IGame game, Rules rules, Ruleset ruleset, Dictionary<string, string?> viewData);
    IInterfaceAction HandleLoadScenario(IGame game, string scnName, Ruleset ruleset);
    IInterfaceAction InitNewGame(bool quickStart);
    IImageSource? GetImprovementImage(Improvement improvement, int firstWonderIndex);
    IImageSource? GetAdvanceImage(Advance advance);
    string GetScientistName(int civilizationEpoch);
    CivilopediaProperties GetCivilopediaProperties(CivilopediaEntry civilopediaEntry);
}