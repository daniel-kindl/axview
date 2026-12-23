using System.Xml.Linq;

using Avalonia;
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
        IEnumerable<(Color, Rect)> expected = svg.Descendants()
            .Where(element => element.Name.LocalName == "path")
            .Select(path => (Color.Parse(path.Attribute("stroke")!.Value), Geometry.Parse(path.Attribute("d")!.Value).Bounds));
        Border face = Assert.IsType<Border>(AppIcon.CreateFace(48));

        IEnumerable<(Color, Rect)> actual = StrokesOf(face)
            .Select(stroke => (Assert.IsType<SolidColorBrush>(stroke.Stroke).Color, stroke.Data!.Bounds));

        Assert.Equal(expected, actual);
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
