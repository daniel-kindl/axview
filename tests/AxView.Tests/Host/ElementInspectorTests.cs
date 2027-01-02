extern alias host;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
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

        string[] details = [.. new ElementDescription(box).Collect().Select(detail => $"{detail.Name}: {detail.Value}")];

        Assert.Equal(
            [
                "Size: 120 × 48", "Alignment: Stretch, Stretch", "Margin: 8, 4", "Padding: 1, 2, 3, 4",
                "Background: #80FF0000", "Border: None", "Radius: 4",
            ],
            details);
    }

    [AvaloniaFact]
    public void Describe_GivesTheBorderTheTextAndTheState()
    {
        Button button = new()
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Top,
            MinWidth = 80,
            MaxHeight = 60,
            BorderBrush = Brushes.Red,
            BorderThickness = new Thickness(1, 2),
            Opacity = 0.5,
            FontWeight = FontWeight.Bold,
            FontStyle = FontStyle.Italic,
            FontFamily = new FontFamily("Inter"),
            IsEnabled = false,
            DataContext = "text",
            Classes = { "primary", "wide" },
        };

        IReadOnlyList<ElementDetail> details = new ElementDescription(button).Collect();

        Assert.Equal("Left, Bottom", ValueOf(details, "Alignment"));
        Assert.Equal("Center, Top", ValueOf(details, "Content"));
        Assert.Equal("80 × 0", ValueOf(details, "Min size"));
        Assert.Equal("None × 60", ValueOf(details, "Max size"));
        Assert.Equal("#FF0000", ValueOf(details, "Border"));
        Assert.Same(Brushes.Red, details.Single(detail => detail.Name == "Border").Brush);
        Assert.Equal("1, 2", ValueOf(details, "Border width"));
        Assert.Equal("0.5", ValueOf(details, "Opacity"));
        Assert.Equal("Inter", ValueOf(details, "Font"));
        Assert.Equal("Bold", ValueOf(details, "Weight"));
        Assert.Equal("Italic", ValueOf(details, "Style"));
        Assert.Equal("primary wide", ValueOf(details, "Classes"));
        Assert.Equal("No", ValueOf(details, "Enabled"));
        Assert.Equal("String", ValueOf(details, "DataContext"));
    }

    [AvaloniaFact]
    public void Describe_GivesThePlaceInTheParent()
    {
        TextBlock cell = new() { [Grid.RowProperty] = 1, [Grid.ColumnProperty] = 2, [Grid.ColumnSpanProperty] = 3 };
        Border docked = new() { [DockPanel.DockProperty] = Dock.Right };
        TextBlock placed = new() { [Canvas.LeftProperty] = 12.0, [Canvas.TopProperty] = 4.0 };
        _ = new Grid { Children = { cell } };
        _ = new DockPanel { Children = { docked, new Border() } };
        _ = new Canvas { Children = { placed } };

        Assert.Equal("1", ValueOf(new ElementDescription(cell).Collect(), "Row"));
        Assert.Equal("2, span 3", ValueOf(new ElementDescription(cell).Collect(), "Column"));
        Assert.Equal("Right", ValueOf(new ElementDescription(docked).Collect(), "Dock"));
        Assert.Equal("12", ValueOf(new ElementDescription(placed).Collect(), "Left"));
        Assert.Equal("4", ValueOf(new ElementDescription(placed).Collect(), "Top"));
        Assert.Null(ValueOf(new ElementDescription(placed).Collect(), "Right"));
    }

    [AvaloniaFact]
    public void Describe_GivesTheLayoutOfAPanelAndOfAText()
    {
        StackPanel panel = new() { Orientation = Orientation.Horizontal, Spacing = 8 };
        TextBlock text = new() { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Right, LineHeight = 20 };

        Assert.Equal("Horizontal", ValueOf(new ElementDescription(panel).Collect(), "Orientation"));
        Assert.Equal("8", ValueOf(new ElementDescription(panel).Collect(), "Spacing"));
        Assert.Equal("Right", ValueOf(new ElementDescription(text).Collect(), "Text align"));
        Assert.Equal("Wrap", ValueOf(new ElementDescription(text).Collect(), "Wrapping"));
        Assert.Equal("20", ValueOf(new ElementDescription(text).Collect(), "Line height"));
    }

    [AvaloniaFact]
    public void Describe_KeepsTheDetailsOfAGroupTogether()
    {
        IReadOnlyList<string> groups = [.. new ElementDescription(new Button { Classes = { "primary" } }).Collect().Select(detail => detail.Group)];

        Assert.Equal(["Layout", "Look", "Text", "Element"], groups.Distinct());
        Assert.Equal(groups, groups.Distinct().SelectMany(group => groups.Where(other => other == group)));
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
    public void Find_InTheMiddleOfAnEmptyBorder_GivesTheElementBelow()
    {
        Assert.Equal("below", FindIn(CreateView(), new Point(50, 50))?.Name);
        Assert.Equal("frame", FindIn(CreateView(), new Point(2, 50))?.Name);

        static Panel CreateView()
        {
            Border below = new() { Name = "below", Background = Brushes.Red };
            Border frame = new() { Name = "frame", BorderBrush = Brushes.Blue, BorderThickness = new Thickness(4), Background = Brushes.Transparent };
            return new Panel { Width = 100, Height = 100, Children = { below, frame } };
        }
    }

    [AvaloniaFact]
    public void Find_InTheMiddleOfAnEmptyShape_GivesTheElementBelow()
    {
        Border below = new() { Background = Brushes.Red };
        Rectangle frame = new() { Stroke = Brushes.Blue, StrokeThickness = 4 };

        Assert.Same(below, FindIn(new Panel { Width = 100, Height = 100, Children = { below, frame } }, new Point(50, 50)));
    }

    [AvaloniaFact]
    public void ElementPath_AfterAMove_FindsNoOtherElement()
    {
        StackPanel first = new() { Children = { Item("One"), Item("Two"), Item("Three") } };
        StackPanel moved = new() { Children = { Item("Two"), Item("One"), Item("Three") } };
        StackPanel replaced = new() { Children = { Item("Two"), Item("Three"), Item("Four") } };
        StackPanel movedParent = new() { Children = { new Border { Child = Item("Two") }, new Border { Child = Item("One") } } };
        StackPanel parent = new() { Children = { new Border { Child = Item("One") }, new Border { Child = Item("Two") } } };

        Assert.Null(ElementPath.Of(first, first.Children[0])?.FindIn(moved));
        Assert.Same(moved.Children[2], ElementPath.Of(first, first.Children[2])?.FindIn(moved));
        Assert.Null(ElementPath.Of(first, first.Children[0])?.FindIn(replaced));
        Assert.Null(ElementPath.Of(parent, ((Border)parent.Children[0]).Child!)?.FindIn(movedParent));

        static Button Item(string text) => new() { Content = text };
    }

    [AvaloniaFact]
    public void ElementPath_AfterAMoveOfElementsWithTheSameName_FindsNoOtherElement()
    {
        StackPanel first = new() { Children = { Item("One"), Item("Two") } };
        StackPanel moved = new() { Children = { Item("Two"), Item("One") } };
        StackPanel removed = new() { Children = { Item("Two") } };

        ElementPath? path = ElementPath.Of(first, first.Children[0]);

        Assert.Null(path?.FindIn(moved));
        Assert.Null(path?.FindIn(removed));

        static TextBlock Item(string text) => new() { Name = "title", Text = text };
    }

    [AvaloniaFact]
    public void ElementPath_WithAnEqualSiblingBeforeTheSave_FindsNothing()
    {
        StackPanel first = new() { Children = { Item("One"), Item("One") } };
        StackPanel firstRemoved = new() { Children = { Item("One"), Item("Two") } };

        Assert.Null(ElementPath.Of(first, first.Children[0])?.FindIn(firstRemoved));

        static Button Item(string text) => new() { Content = text };
    }

    [AvaloniaFact]
    public void Find_AtAStrokeWithoutAThickness_GivesTheElementBelow()
    {
        Border below = new() { Background = Brushes.Red };
        Rectangle frame = new() { Stroke = Brushes.Blue, StrokeThickness = 0 };

        Assert.Same(below, FindIn(new Panel { Width = 100, Height = 100, Children = { below, frame } }, new Point(1, 50)));
    }

    [Theory]
    [InlineData("file:///App/Main%20View.axaml", "Main View.axaml")]
    [InlineData("Views/Main.axaml", "Main.axaml")]
    public void SourceFileName_IsTheLastPart(string source, string expected) =>
        Assert.Equal(expected, SourceLines.FileName(new Uri(source, UriKind.RelativeOrAbsolute)));

    [AvaloniaFact]
    public void ElementPath_WithTwoPictures_ThatLookTheSameInTheMark_FindsNothing()
    {
        StackPanel first = new() { Children = { Icon("M0,0 L9,9"), Icon("M0,9 L9,0") } };
        StackPanel moved = new() { Children = { Icon("M0,9 L9,0"), Icon("M0,0 L9,9") } };

        Assert.Null(ElementPath.Of(first, first.Children[0])?.FindIn(moved));

        static Avalonia.Controls.Shapes.Path Icon(string data) => new() { Data = Geometry.Parse(data) };
    }

    [AvaloniaFact]
    public void ElementPath_AfterAMoveInAGrid_FindsNoOtherElement()
    {
        Grid first = new() { Children = { Box(0), Box(1) } };
        Grid moved = new() { Children = { Box(1), Box(0) } };
        Grid same = new() { Children = { Box(0), Box(1) } };

        ElementPath? path = ElementPath.Of(first, first.Children[0]);

        Assert.Null(path?.FindIn(moved));
        Assert.Same(same.Children[0], path?.FindIn(same));

        static CheckBox Box(int row)
        {
            CheckBox box = new();
            Grid.SetRow(box, row);
            return box;
        }
    }

    [AvaloniaTheory]
    [InlineData(2, 2, "below")]
    [InlineData(98, 98, "below")]
    [InlineData(10, 10, "round")]
    [InlineData(50, 2, "round")]
    public void Find_AtARoundCorner_GivesTheVisibleElement(double x, double y, string expected)
    {
        Border below = new() { Name = "below", Background = Brushes.Red };
        Border round = new() { Name = "round", Background = Brushes.Blue, CornerRadius = new CornerRadius(20) };

        Assert.Equal(expected, FindIn(new Panel { Width = 100, Height = 100, Children = { below, round } }, new Point(x, y))?.Name);
    }

    [AvaloniaFact]
    public void Find_AtACornerThatTheParentClips_GivesTheElementBelow()
    {
        Border below = new() { Background = Brushes.Red };
        Border card = new() { CornerRadius = new CornerRadius(20), ClipToBounds = true, Child = new Border { Background = Brushes.Blue } };

        Assert.Same(below, FindIn(new Panel { Width = 100, Height = 100, Children = { below, card } }, new Point(2, 2)));
    }

    [AvaloniaFact]
    public void ElementPath_AfterAnEdit_FindsTheElement()
    {
        StackPanel first = new() { Children = { new Button { Content = "One" }, new Button { Content = "Two" } } };
        StackPanel edited = new() { Children = { new Button { Content = "One" }, new Button { Content = "Two", Margin = new Thickness(8) } } };

        Assert.Same(edited.Children[1], ElementPath.Of(first, first.Children[1])?.FindIn(edited));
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

    private static string? ValueOf(IReadOnlyList<ElementDetail> details, string name) =>
        details.SingleOrDefault(detail => detail.Name == name)?.Value;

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
