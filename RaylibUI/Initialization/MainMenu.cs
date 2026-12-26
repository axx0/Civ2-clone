using Civ2engine;
using Civ2engine.IO;
using Model;
using Model.Core;
using Model.InterfaceActions;
using RaylibUtils;
using Civ2;
using Model.Controls;
using Raylib_CSharp.Windowing;
using Raylib_CSharp.Rendering;
using Raylib_CSharp.Colors;
using RaylibUI.BasicTypes.Controls;
using RaylibUI.Controls;

namespace RaylibUI.Initialization;

public class MainMenu : BaseScreen
{
    private readonly Action _shutdownApp;
    private readonly Action<IGame, IDictionary<string, string?>?> _startGame;
    private IInterfaceAction _currentAction;
    private List<ImagePanel> _imagePanels = new();
    private ScreenBackground? _background;
    
    private readonly SoundManager _soundManager;

    public MainMenu(Main main, Action shutdownApp, Action<IGame, IDictionary<string, string?>?> startGame, SoundManager soundManager) : base(main)
    {
        _shutdownApp = shutdownApp;
        _startGame = startGame;
        _soundManager = soundManager;

        InterfaceChanged(soundManager);

        _currentAction = main.ActiveInterface.GetInitialAction();
        ProcessAction(_currentAction);
    }

    private void ProcessAction(IInterfaceAction action)
    {
        _currentAction = action;
        switch (action)
        {
            case StartGame start:
                _soundManager.Music.Stop();
                _startGame(start.Game, start.ViewData);
                break;
            case ExitAction:
                _shutdownApp();
                break;
            case MenuAction menuAction:
            {
                var menu = menuAction.DialogElement;
                UpdateDecorations(menu);


                    ShowDialog(new CivDialog(MainWindow, menu, HandleButtonClick, PlayButtonSound));
                    break;
            }
            case FileAction fileAction:
                _imagePanels.Clear();
                
                ShowDialog(new FileDialog(MainWindow,fileAction.FileInfo.Title, Settings.Civ2Path, (fileName) =>
                {
                    return fileAction.FileInfo.Filters.Any(filter => filter.IsMatch(fileName));
                }, HandleFileSelection, playButtonSound: PlayButtonSound));
                break;
        }
    }

    private void PlayButtonSound() =>
        _soundManager.PlayMenuButton((MainWindow.ActiveRuleSet?.Paths ?? []).Concat(Settings.SearchPaths));

    private bool HandleFileSelection(string? fileName)
    {
        DialogResult res;
        if (!string.IsNullOrWhiteSpace(fileName))
        {
            res = new DialogResult(Labels.Ok, 0,
                TextValues: new Dictionary<string, string> { { "FileName", fileName } });
        }
        else
        {
            res = new DialogResult(Labels.Cancel, 1);
        }

        ProcessAction(MainWindow.ActiveInterface.ProcessDialog(_currentAction.Name, res));
        return true;
    }

    private void UpdateDecorations(DialogElements dialog)
    {
        var existingPanels = _imagePanels.ToList();
        var newPanels = new List<ImagePanel>();
        foreach (var d in dialog.Decorations)
        {
            var key = d.Image.GetKey();
            var existing = existingPanels.FirstOrDefault(p => p.Key == key);
            if (existing != null)
            {
                existingPanels.Remove(existing);
                newPanels.Add(existing);
                existing.Location = d.Location;
            }
            else
            {
                var panel = new ImagePanel(MainWindow.ActiveInterface, key, d.Image, d.Location);
                newPanels.Add(panel);
            }
        }
        _imagePanels = newPanels;
    }



    private void HandleButtonClick(string button, int selectedIndex, IList<bool> checkboxStates,
        IDictionary<string, string>? textBoxValues)
    {
        ProcessAction(MainWindow.ActiveInterface.ProcessDialog(_currentAction.Name,
            new DialogResult(button, selectedIndex, checkboxStates, TextValues: textBoxValues)));

    }

    public override void Draw(bool pulse)
    {
        var screenWidth = Window.GetScreenWidth();
        var screenHeight = Window.GetScreenHeight();

        var titleImg = MainWindow.ActiveInterface.ScenTitleImage;
        if (titleImg != null)
        {
            var titleTexture = TextureCache.GetImage(titleImg, MainWindow.ActiveInterface);
            Graphics.ClearBackground(_background.Background);
            Graphics.DrawTexture(titleTexture, (screenWidth - titleTexture.Width) / 2, (screenHeight - titleTexture.Height) / 2, Color.White);
        }
        else if (_background == null)
        {
            Graphics.ClearBackground(new Color(143, 123, 99, 255));
        }
        else
        {
            Graphics.ClearBackground(_background.Background);
            Graphics.DrawTexture(_background.CentreImage, (screenWidth- _background.CentreImage.Width)/2, (screenHeight-_background.CentreImage.Height)/2, Color.White);
        }
        foreach (var panel in _imagePanels)
        {
            if (titleImg == null)
                panel.Draw();
        }
        
        base.Draw(pulse);
    }

    public override void InterfaceChanged(SoundManager soundManager)
    {
        var folders = (MainWindow.ActiveRuleSet?.Paths ?? []).Concat(Settings.SearchPaths);
        var menuLoop = SoundManager.FindSound("MENULOOP", folders);        if (menuLoop != null)
            soundManager.Music.Play(menuLoop);
        else
            soundManager.Music.Stop();

        _background = CreateBackgroundImage();
    }

    public ScreenBackground? CreateBackgroundImage()
    {
        var backGroundImage = MainWindow.ActiveInterface.PicSources["backgroundImage"][0];
        if (backGroundImage != null)
        {
            var img = Images.ExtractBitmap(backGroundImage, MainWindow.ActiveInterface);
            var colour = img.GetColor(0, 0);
            return new ScreenBackground(colour, TextureCache.GetImage(backGroundImage, MainWindow.ActiveInterface));
        }

        return null;
    }
}