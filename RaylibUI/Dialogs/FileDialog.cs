using Civ2engine;
using Civ2engine.Enums;
using Civ2engine.MapObjects;
using Model;
using Model.Controls;
using Model.Images;
using Raylib_CSharp.Colors;
using Raylib_CSharp.Interact;
using Raylib_CSharp.Windowing;
using RaylibUI.BasicTypes;
using RaylibUI.BasicTypes.Controls;
using RaylibUI.Controls;
using RaylibUtils;
using System.IO;
using System.Numerics;
using Civ2engine.IO;

namespace RaylibUI;

public class FileDialog : DynamicSizingDialog
{
    private const string ParentDirectory = "(Parent Directory)";
    private readonly Func<string, bool> _isValidSelectionCallback;
    private readonly Func<string?, bool> _onSelectionCallback;
    private readonly bool _selectionMode;
    private string _currentDirectory;
    private readonly Listbox _listbox;
    private readonly LabelControl _directoryLabel;
    private readonly TextBox _textBox;
    private readonly Button _okButton;
    private readonly TableLayoutPanel _innerPanel;
    private bool _isRoot;
    private readonly IUserInterface? _active;
    private Dictionary<string, GameVersionType?> _fileList;
    private readonly Action? _playButtonSound;

    /// <param name="playButtonSound">Played when OK, Cancel, Enter or Escape closes the dialog (null: no sound)</param>
    public FileDialog(Main host, string title, string baseDirectory, Func<string, bool> isValidSelectionCallback,
        Func<string?, bool> onSelectionCallback, string? initialFileName = null, bool selectionMode = true,
        Action? playButtonSound = null) : base(host, title, requestedWidth: 950)
    {
        _isValidSelectionCallback = isValidSelectionCallback;
        _onSelectionCallback = onSelectionCallback;
        _selectionMode = selectionMode;
        _playButtonSound = playButtonSound;
        _active = host.ActiveInterface;

        var innerLayout = new TableLayout();

        _directoryLabel = new LabelControl(this, "", true, font: _active?.Look.StatusPanelLabelFont, 
            colorFront: _active?.Look.StatusPanelLabelColor, colorShadow: _active?.Look.StatusPanelLabelColorShadow, shadowOffset: new(1, 1));
        innerLayout.Add(_directoryLabel, 0, 0);

        SetDirectoryLocation(baseDirectory);
        BuildFileList(false);
        _listbox = new Listbox(this)
        {
            Looks = _active?.GetListboxLooks(ListboxType.Default) ?? new(),
            Columns = 5,
            VerticalScrollbar = false,
            Groups = MakeListboxEntries()
        };
        _listbox.ItemSelected += ItemSelected;
        innerLayout.Add(_listbox, 1, 0, new Padding(2, 2, 2, 2), stretch: true);

        _innerPanel = new TableLayoutPanel(this)
        {
            TableLayout = innerLayout
        };
        Controls.Add(_innerPanel);

        _textBox = new TextBox(this, initialFileName ?? string.Empty, 600, TestSelection);
        _okButton = new Button(this, _active == null ? Labels.Ok : Labels.For(LabelIndex.OK));
        _okButton.Click += OkClicked;
        var menuBar = new ControlGroup(this, flexElement: 0);
        menuBar.AddChild(_textBox);
        menuBar.AddChild(_okButton);
        var cancelButton = new Button(this, _active == null ? Labels.Cancel : Labels.For(LabelIndex.Cancel));
        cancelButton.Click += CancelButtonOnClick;
        menuBar.AddChild(cancelButton);
        Controls.Add(menuBar);
        SetButtons(menuBar);

        _textBox.TextChanged += (sender, args) =>
        {
            _okButton.Enabled = _isValidSelectionCallback(Path.Combine(_currentDirectory, _textBox.Text));
        };

        Focused = _listbox;
    }

    private List<ListboxGroup> MakeListboxEntries()
    {
        List<ListboxGroup> lists = [];
        for (int i = 0; i < _fileList.Count; i++)
        {
            var iconIndex = _fileList.ElementAt(i).Value switch
            {
                null => 0,
                GameVersionType.CiC => 1,
                GameVersionType.Fw => 2,
                GameVersionType.Mge => 3,
                GameVersionType.ToT10 or GameVersionType.ToT11 => 4,
                GameVersionType.Json => 5,
                _ => 1
            };

            lists.Add(new ListboxGroup
            {
                Elements =
                [ new ListboxGroupElement { Icon = _active?.Look.DiskIcons[iconIndex] },
                  new ListboxGroupElement { Text = _fileList.ElementAt(i).Key, VerticalAlignment = VerticalAlignment.Center } ],
                Height = Images.GetImageHeight(_active?.Look.DiskIcons[0], _active)
            });
        }
        return lists;
    }
    
    private void SetDirectoryLocation(string directory)
    {
        _directoryLabel.Text = $" Contents of: {directory}";

        _isRoot = string.IsNullOrWhiteSpace(Path.GetDirectoryName(directory));
        _currentDirectory = directory;
    }

    private void CancelButtonOnClick(object? sender, MouseEventArgs e)
    {
        _playButtonSound?.Invoke();
        _onSelectionCallback(null);
    }

    private void OkClicked(object? sender, MouseEventArgs args)
    {
        var path = Path.Combine(_currentDirectory, _textBox.Text);
        if (_isValidSelectionCallback(path))
        {
            _playButtonSound?.Invoke();
            _onSelectionCallback(path);
        }
    }

    public override void OnKeyPress(KeyboardKey key)
    {
        switch (key)
        {
            case KeyboardKey.Enter:
            case KeyboardKey.KpEnter:
                _listbox.EnterPressed();
                var path = Path.Combine(_currentDirectory, _textBox.Text);
                if (_isValidSelectionCallback(path))
                {
                    _playButtonSound?.Invoke();
                    _onSelectionCallback(path);
                }
                return;
            case KeyboardKey.Escape:
                _playButtonSound?.Invoke();
                _onSelectionCallback(null);
                return;
        }

        base.OnKeyPress(key);
    }

    private void ItemSelected(object? sender, ListboxSelectionEventArgs args)
    {
        var text = _fileList.ElementAt(args.Index).Key;
        if (!args.Soft)
        {
            if (text == ParentDirectory)
            {
                var parent = Path.GetDirectoryName(_currentDirectory);
                if (!string.IsNullOrWhiteSpace(parent))
                {
                    SetDirectoryLocation(parent);
                    BuildFileList(true);
                    text = "";
                    _listbox.Groups = MakeListboxEntries();
                    _listbox.OnResize();
                }
            }
            else
            {
                var canPath = Path.Combine(_currentDirectory, text);
                if (Directory.Exists(canPath) && (!_isValidSelectionCallback(text) || text == _textBox.Text))
                {
                    SetDirectoryLocation(canPath);
                    BuildFileList(true);
                    text = "";
                    _listbox.Groups = MakeListboxEntries();
                    _listbox.OnResize();
                }
            }
        }

        if (_selectionMode)
        {
            _textBox.SetText(text);
        }
    }

    private void TestSelection(string file)
    {
        var path = Path.Combine(_currentDirectory, file);
        if (_isValidSelectionCallback(path))
        {
            _onSelectionCallback(path);
        }
        if (Directory.Exists(path))
        {
            SetDirectoryLocation(path);
            BuildFileList(true);
        }
    }

    private void BuildFileList(bool refresh)
    {
        _fileList = _isRoot ? new() : new() { { ParentDirectory, null } };
        var valid = new List<bool>() { false };
        foreach (var directory in Directory.EnumerateDirectories(_currentDirectory))
        {
            if (directory.StartsWith('.')) continue;
            _fileList.Add(Path.GetFileName(directory), null);
            valid.Add(_isValidSelectionCallback(directory));
        }

        var files = Directory.EnumerateFiles(_currentDirectory).Where(file => _isValidSelectionCallback(file)).Select(Path.GetFileName)!;

        // Get civ2 version of files, files whose version can't be determined are left out of the list
        foreach (var file in files)
        {
            var version = GetCiv2Version(Path.Combine(_currentDirectory, file));
            if (version == null) continue;

            _fileList.Add(file, version);
        }
    }

    /// <summary>
    /// Version of the game file, or null if it can't be determined (file too short or unreadable)
    /// </summary>
    private GameVersionType? GetCiv2Version(string filePath)
    {
        var buffer = new byte[11];
        int bytesRead;
        try
        {
            using FileStream fs = new(filePath, FileMode.Open, FileAccess.Read);
            bytesRead = fs.Read(buffer, 0, 11);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        if (bytesRead < 11)
        {
            return null;
        }
        return buffer[0] == 123 ? GameVersionType.Json : (GameVersionType)buffer[10];  // json always starts with {
    }
}
