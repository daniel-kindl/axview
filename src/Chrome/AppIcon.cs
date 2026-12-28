using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

using ShapePath = Avalonia.Controls.Shapes.Path;

namespace AxView.Chrome;

/// <summary>The icon of the AxView windows: a rounded square with the axis monogram.</summary>
/// <remarks>
/// The right leg of the A is also the first stroke of the x. The second stroke of the x is cyan.
/// The code draws the icon. Thus the host needs no resource file in the target runtime.
/// <c>docs/images/icon.svg</c> has the same geometry.
/// </remarks>
internal static class AppIcon
{
    private const int Size = 64;

    // The geometry is on a grid of 64 units.
    /// <summary>The path data of the A. The second stroke of the x cuts its right leg into two parts.</summary>
    public const string LetterA =
        "M30.1,14.8 L33.9,14.8 L43.0,28.8 L38.9,35.2 L32.0,24.6 L16.1,49.2 L7.9,49.2 Z " +
        "M49.6,39.1 L56.1,49.2 L47.9,49.2 L45.5,45.5 Z";

    /// <summary>The path data of the second stroke of the x.</summary>
    public const string SecondStroke = "M47.4,26.0 L55.6,26.0 L40.5,49.2 L32.4,49.2 Z";

    private const string InkColor = "#14213D";
    private const string WhiteColor = "#FFFFFF";
    private const string CyanColor = "#4CC9F0";
    private const double CornerRatio = 13.0 / 64;
    private static readonly Lazy<WindowIcon> icon = new(Draw);

    /// <summary>The style class of the control that <see cref="CreateFace"/> gives.</summary>
    /// <remarks>The icon has fixed brand colors. They do not follow the theme variant.</remarks>
    public const string FaceClass = "axview-app-icon";

    /// <summary>Gets the icon. All windows share one instance.</summary>
    public static WindowIcon Get() => icon.Value;

    /// <summary>Creates the icon as a control, for example for the header of a window.</summary>
    /// <param name="size">The width and the height, in device-independent pixels.</param>
    /// <returns>A new control.</returns>
    public static Control CreateFace(double size) =>
        new Border
        {
            Width = size,
            Height = size,
            Background = new SolidColorBrush(Color.Parse(InkColor)),
            CornerRadius = new CornerRadius(size * CornerRatio),
            Classes = { FaceClass },
            Child = new Viewbox
            {
                Child = new Canvas
                {
                    Width = Size,
                    Height = Size,
                    Children = { CreateShape(LetterA, WhiteColor), CreateShape(SecondStroke, CyanColor) },
                },
            },
        };

    /// <summary>Creates one shape of the monogram.</summary>
    /// <param name="geometry">The path data, on the grid of the icon.</param>
    /// <param name="color">The color of the shape.</param>
    private static ShapePath CreateShape(string geometry, string color) =>
        new()
        {
            Data = Geometry.Parse(geometry),
            Fill = new SolidColorBrush(Color.Parse(color)),
        };

    private static WindowIcon Draw()
    {
        Control face = CreateFace(Size);
        face.Measure(new Size(Size, Size));
        face.Arrange(new Rect(0, 0, Size, Size));

        // The icon copies the pixels. Dispose the bitmap.
        using RenderTargetBitmap bitmap = new(new PixelSize(Size, Size));
        bitmap.Render(face);
        return new WindowIcon(bitmap);
    }
}
