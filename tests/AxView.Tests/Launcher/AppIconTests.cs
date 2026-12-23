using System.Globalization;
using System.Xml.Linq;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;

using AxView.Picker;
using AxView.Protocol;
using AxView.Tests.Fixtures;

using ShapePath = Avalonia.Controls.Shapes.Path;

namespace AxView.Tests.Launcher;

public sealed class AppIconTests
{
    [AvaloniaFact]
    public void Get_GivesTheSameIconEachTime() => Assert.Same(AppIcon.Get(), AppIcon.Get());

    [AvaloniaFact]
    public void CreateFace_GivesTheIconAsAControlInTheSize()
    {
        Border face = Assert.IsType<Border>(AppIcon.CreateFace(48));

        Assert.Equal(48, face.Width);
        Assert.Equal(48, face.Height);
        Assert.Equal(2, StrokesOf(face).Count);
    }

    [AvaloniaFact]
    public void CreateFace_HasTheStrokesAndTheColorsOfTheSvgIcon()
    {
        XDocument svg = XDocument.Load(Path.Combine(FindRepository(), "docs", "images", "icon.svg"));
        XElement[] paths = [.. svg.Descendants().Where(element => element.Name.LocalName == "path")];
        IEnumerable<Color> expectedColors = paths.Select(path => Color.Parse(path.Attribute("stroke")!.Value));
        Border face = Assert.IsType<Border>(AppIcon.CreateFace(48));

        List<ShapePath> strokes = StrokesOf(face);

        Assert.Equal([AppIcon.LetterA, AppIcon.SecondStroke], paths.Select(path => path.Attribute("d")!.Value));
        Assert.Equal(expectedColors, strokes.Select(stroke => Assert.IsType<SolidColorBrush>(stroke.Stroke).Color));
        double strokeWidth = double.Parse(paths[0].Parent!.Attribute("stroke-width")!.Value, CultureInfo.InvariantCulture);
        Assert.All(strokes, stroke => Assert.Equal(strokeWidth, stroke.StrokeThickness));
        string tile = svg.Descendants().Single(element => element.Name.LocalName == "rect").Attribute("fill")!.Value;
        Assert.Equal(Color.Parse(tile), Assert.IsType<SolidColorBrush>(face.Background).Color);
    }

    [AvaloniaFact]
    public void PickerWindow_AndAboutDialog_HaveTheIcon()
    {
        using TempDir dir = new();

        PickerWindow picker = new(new RecentFiles(Path.Combine(dir.Path, "settings.json")));
        AboutDialog about = new(new AboutInfo("1.0.0", new DateOnly(2026, 10, 2), "11.3.22"));

        Assert.Same(AppIcon.Get(), picker.Icon);
        Assert.Same(AppIcon.Get(), about.Icon);
    }

    private static List<ShapePath> StrokesOf(Border face) =>
        [.. Assert.IsType<Canvas>(Assert.IsType<Viewbox>(face.Child).Child).Children.Cast<ShapePath>()];

    private static string FindRepository()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while ((directory is not null) && !File.Exists(Path.Combine(directory.FullName, "DESIGN.md")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The test does not run in the repository.");
    }
}
