using Raylib_CSharp.Colors;
using Raylib_CSharp.Rendering;
using Model.Images;
using RaylibUtils;
using Model.Controls;
using Model;

namespace RaylibUI.BasicTypes.Controls;

public class ImageBox : BaseControl
{
    private readonly IUserInterface _active;

    /// <summary>
    /// An image box showing pictures, units and cities, each with its own scale and offset.
    /// </summary>
    public ImageBox(IControlLayout controller, IList<DialogImage> images, bool eventTransparent = true) : base(controller, eventTransparent)
    {
        _active = controller.MainWindow.ActiveInterface;
        Images = images;
    }

    /// <summary>
    /// An image box showing a single picture that can be swapped (<see cref="Image"/>) and rescaled (<see cref="Scale"/>).
    /// </summary>
    public ImageBox(IControlLayout controller, IImageSource? image, float scale = 1.0f, bool eventTransparent = true) : base(controller, eventTransparent)
    {
        _active = controller.MainWindow.ActiveInterface;
        Image = [image];
        Scale = scale;
    }

    private DialogImageLayout? _layout;

    /// <summary>
    /// Pictures, units and cities to show (replaces <see cref="Image"/>). The box takes the size of all of them.
    /// </summary>
    public IList<DialogImage>? Images
    {
        set
        {
            _layout = value == null ? null : new DialogImageLayout(value, _active, Controller.MainWindow.LocalCivId, Controller.MainWindow.ActiveGame);
            Width = GetPreferredWidth();
            Height = GetPreferredHeight();
        }
    }

    private IImageSource[] _image;
    public IImageSource?[] Image 
    {
        get => _image;
        set 
        {
            _image = value;
            Width = GetPreferredWidth();
            Height = GetPreferredHeight();
        }
    }

    private float _scale = 1.0f;
    public float Scale 
    {
        get => _scale;
        set
        {
            if (value != _scale)
            {
                _scale = value;
                Width = GetPreferredWidth();
                Height = GetPreferredHeight();
            }
        }
    }

    public override int GetPreferredWidth()
    {
        if (_layout != null) return _layout.Width;
        return Image.Select(img => RaylibUtils.Images.GetImageWidth(img, _active, _scale)).Max();
    }

    public override int GetPreferredHeight()
    {
        if (_layout != null) return _layout.Height;
        return Image.Select(img => RaylibUtils.Images.GetImageHeight(img, _active, _scale)).Max();
    }

    private int _width;
    public override int Width
    {
        get
        {
            if (_width == 0)
            {
                _width = GetPreferredWidth();
            }

            return _width;
        }
        set { _width = value; }
    }

    private int _height;
    public override int Height
    {
        get
        {
            if (_height == 0)
            {
                _height = GetPreferredHeight();
            }

            return _height;
        }
        set { _height = value; }
    }

    public override void Draw(bool pulse)
    {
        if (!Visible) return;

        if (_layout != null)
        {
            _layout.Draw(new System.Numerics.Vector2((int)Bounds.X, (int)Bounds.Y));
        }
        else if (_image != null)
        {
            foreach (var image in _image)
            {
                if (image != null)
                {
                    Graphics.DrawTextureEx(TextureCache.GetImage(image),
                        new System.Numerics.Vector2((int)Bounds.X, (int)Bounds.Y), 0f, _scale, Color.White);
                }
            }
        }

        // Draw control's bounds
        //Graphics.DrawRectangleLinesEx(Bounds, 1f, Color.Magenta);

        base.Draw(pulse);
    }
}