extern alias host;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

using AxView.Tests.Fixtures;

using host::AxView.Host.Rendering;

namespace AxView.Tests.Host;

public sealed class ElementInspectorTests
{
    private const string Xmlns = "xmlns=\"https://github.com/avaloniaui\"";

    [AvaloniaFact]
    public void Find_OnATextInAButton_GivesTheButton()
    {
        Button button = new() { Content = "Save", Width = 100, Height = 40 };

        Control? found = FindIn(new Canvas { Children = { button } }, new Point(50, 20));

        Assert.Same(button, found);
    }

    [AvaloniaFact]
    public void Find_BelowATransparentPanel_GivesThePaintedElement()
    {
        Border box = new() { Background = Brushes.Red, Width = 100, Height = 100 };
        Panel view = new() { Width = 100, Height = 100, Children = { box, new Panel() } };

        Assert.Same(box, FindIn(view, new Point(10, 10)));
    }

    [AvaloniaFact]
    public void Find_WithNoPaintedElement_GivesTheFrontElement()
    {
        StackPanel inner = new() { Width = 100, Height = 100 };

        Assert.Same(inner, FindIn(new Panel { Width = 100, Height = 100, Children = { inner } }, new Point(10, 10)));
    }

    [AvaloniaFact]
    public void Find_SkipsAHiddenElement()
    {
        Border box = new() { Background = Brushes.Red };
        Border hidden = new() { Background = Brushes.Blue, IsVisible = false };

        Assert.Same(box, FindIn(new Panel { Width = 100, Height = 100, Children = { box, hidden } }, new Point(10, 10)));
    }

    [AvaloniaFact]
    public void Find_OutsideTheView_GivesNothing()
    {
        Border box = new() { Background = Brushes.Red, Width = 10, Height = 10, ClipToBounds = true };

        Assert.Null(FindIn(box, new Point(-5, -5)));
    }

    [AvaloniaFact]
    public void Describe_GivesTheValuesThatTheElementHas()
    {
        Border box = new()
        {
            Width = 120,
            Height = 48,
            Margin = new Thickness(8, 4),
            Padding = new Thickness(1, 2, 3, 4),
            CornerRadius = new CornerRadius(4),
            Background = new SolidColorBrush(Color.Parse("#80FF0000")),
        };
        _ = FindIn(new Canvas { Children = { box } }, default);

        string[] details = [.. ElementInspector.Describe(box).Select(detail => $"{detail.Name}: {detail.Value}")];

        Assert.Equal(["Size: 120 × 48", "Margin: 8, 4", "Padding: 1, 2, 3, 4", "Background: #80FF0000", "Radius: 4"], details);
    }

    [AvaloniaFact]
    public void SourceLines_GiveTheLineOfAnElement_WhenAvaloniaKeepsIt()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Main.axaml", $"""
            <StackPanel {Xmlns}>
              <TextBlock Text="One" />
              <TextBlock Text="Two" />
            </StackPanel>
            """);
        PreviewRenderer renderer = new(typeof(ElementInspectorTests).Assembly, dir.Path, DesignServices.None);

        StackPanel view = Assert.IsType<StackPanel>(renderer.Render(file).Control);

        Assert.Equal(SourceLines.IsSupported ? new SourceLine("Main.axaml", 3) : null, SourceLines.Find(view.Children[1]));
    }

    [AvaloniaFact]
    public void Find_OnAClippedPart_GivesTheVisibleElementBelow()
    {
        Assert.Equal("clipped", FindIn(CreateView(), new Point(20, 50))?.Name);
        Assert.Equal("below", FindIn(CreateView(), new Point(80, 50))?.Name);

        static Panel CreateView()
        {
            Border below = new() { Name = "below", Background = Brushes.Red };
            Border clipped = new() { Name = "clipped", Background = Brushes.Blue, Clip = new RectangleGeometry(new Rect(0, 0, 50, 100)) };
            return new Panel { Width = 100, Height = 100, Children = { below, clipped } };
        }
    }

    [AvaloniaFact]
    public void ElementPath_AfterANewSibling_FindsTheNamedElement_AndNoOtherElement()
    {
        StackPanel first = new() { Children = { new Button { Name = "save" }, new CheckBox() } };
        StackPanel changed = new() { Children = { new Button(), new Button { Name = "save" }, new CheckBox(), new CheckBox() } };

        ElementPath? named = ElementPath.Of(first, first.Children[0]);
        ElementPath? unnamed = ElementPath.Of(first, first.Children[1]);

        Assert.Same(changed.Children[1], named?.FindIn(changed));
        Assert.Null(unnamed?.FindIn(changed));
    }

    [AvaloniaFact]
    public void ElementPath_FindsTheSamePlaceInANewView()
    {
        StackPanel first = new() { Children = { new TextBlock(), new Button() } };
        StackPanel second = new() { Children = { new TextBlock(), new Button() } };
        StackPanel changed = new() { Children = { new Button(), new TextBlock() } };

        ElementPath? path = ElementPath.Of(first, first.Children[1]);

        Assert.NotNull(path);
        Assert.Same(second.Children[1], path.FindIn(second));
        Assert.Null(path.FindIn(changed));
        Assert.Null(path.FindIn(new StackPanel()));
        Assert.Null(ElementPath.Of(first, new Button()));
    }

    // The controls need a theme to have a template.
    private static Control? FindIn(Control view, Point point)
    {
        Application app = Application.Current ?? throw new InvalidOperationException("The headless app is not running.");
        FluentTheme theme = [];
        app.Styles.Add(theme);
        try
        {
            Window window = new() { Content = view };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            Control? found = ElementInspector.Find(view, point);
            window.Close();
            return found;
        }
        finally
        {
            _ = app.Styles.Remove(theme);
        }
    }
}
