extern alias host;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Themes.Fluent;

using host::AxView.Host.Rendering;

namespace AxView.Tests.Host;

public sealed class LayoutCheckTests
{
    private const double ViewWidth = 300;
    private const double ViewHeight = 200;
    private const string LongText = "This text is much longer than the space that it gets";

    [AvaloniaFact]
    public void Find_InAGoodView_GivesNoFinding()
    {
        StackPanel view = new()
        {
            Children = { Text("Title"), Text("Detail"), new Button { Content = "Save", Width = 80, Height = 32 } },
        };

        Assert.Empty(Find(view));
    }

    [AvaloniaFact]
    public void Find_ATextThatIsWiderThanItsSpace_GivesCutText()
    {
        TextBlock text = Text(LongText);
        text.Name = "lblTitle";
        text.Width = 60;
        text.HorizontalAlignment = HorizontalAlignment.Left;

        LayoutFinding finding = Assert.Single(Find(new StackPanel { Children = { text } }));

        Assert.Equal(LayoutRule.CutText, finding.Rule);
        Assert.Equal("TextBlock#lblTitle", finding.Element);
        Assert.StartsWith("This text", finding.Text, StringComparison.Ordinal);
        Assert.Equal(0, finding.X);
        Assert.Equal(60, finding.Width);
    }

    [AvaloniaFact]
    public void Find_AWrappedTextThatIsHigherThanItsSpace_GivesCutText()
    {
        TextBlock text = Text(LongText);
        text.TextWrapping = TextWrapping.Wrap;
        text.Width = 100;
        text.Height = 20;

        LayoutFinding finding = Assert.Single(Find(new StackPanel { Children = { text } }));

        Assert.Equal(LayoutRule.CutText, finding.Rule);
    }

    // The author asks for the cut with these properties.
    [AvaloniaFact]
    public void Find_ATextWithTrimmingOrMaxLines_GivesNoFinding()
    {
        TextBlock trimmed = Text(LongText);
        trimmed.Width = 60;
        trimmed.TextTrimming = TextTrimming.CharacterEllipsis;
        TextBlock limited = Text(LongText);
        limited.Width = 100;
        limited.TextWrapping = TextWrapping.Wrap;
        limited.MaxLines = 1;

        Assert.Empty(Find(new StackPanel { Children = { trimmed, limited } }));
    }

    [AvaloniaFact]
    public void Find_ATextThatAParentCuts_GivesCutText()
    {
        Border parent = new()
        {
            Width = 60,
            Height = 30,
            ClipToBounds = true,
            Child = new Canvas { Children = { Text(LongText) } },
        };

        Assert.Equal(LayoutRule.CutText, Assert.Single(Find(parent)).Rule);
    }

    [AvaloniaFact]
    public void Find_AControlOutsideTheView_GivesOutsideView()
    {
        Button button = new() { Content = "Save", Width = 80, Height = 32 };
        Canvas.SetLeft(button, ViewWidth - 20);
        Canvas view = new() { Children = { button } };

        LayoutFinding finding = Assert.Single(Find(view));

        Assert.Equal(LayoutRule.OutsideView, finding.Rule);
        Assert.Equal("Button", finding.Element);
    }

    [AvaloniaFact]
    public void Find_AControlThatTheUserCanScrollTo_GivesNoFinding()
    {
        ScrollViewer view = new()
        {
            Content = new StackPanel
            {
                Children = { new Border { Height = 1000 }, Text("End"), new Button { Content = "Save", Width = 80, Height = 32 } },
            },
        };

        Assert.Empty(Find(view));
    }

    [AvaloniaFact]
    public void Find_AControlBesideAVerticalScrollArea_GivesOutsideView()
    {
        Button button = new() { Content = "Save", Width = 80, Height = 32 };
        Canvas.SetLeft(button, ViewWidth - 20);
        ScrollViewer view = new()
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = new Canvas { Height = 1000, Children = { button } },
        };

        Assert.Equal(LayoutRule.OutsideView, Assert.Single(Find(view)).Rule);
    }

    [AvaloniaFact]
    public void Find_TwoTextsAtTheSamePlace_GivesOverlappingText()
    {
        Panel view = new() { Children = { Text("First"), Text("Second") } };

        LayoutFinding finding = Assert.Single(Find(view));

        Assert.Equal(LayoutRule.OverlappingText, finding.Rule);
        Assert.Equal("Second", finding.Text);
        Assert.Contains("First", finding.Message, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public void Find_ATextBelowAnOpaquePanel_GivesNoFinding()
    {
        Panel view = new()
        {
            Children = { Text("Page"), new Border { Background = Brushes.White, Child = Text("Dialog") } },
        };

        Assert.Empty(Find(view));
    }

    [AvaloniaFact]
    public void Find_AHiddenText_GivesNoFinding()
    {
        TextBlock hidden = Text("Hidden");
        hidden.IsVisible = false;
        TextBlock transparent = Text("Transparent");
        transparent.Opacity = 0;

        Assert.Empty(Find(new Panel { Children = { Text("Shown"), hidden, transparent } }));
    }

    [AvaloniaFact]
    public void Find_AGrayTextOnWhite_GivesLowContrast()
    {
        TextBlock text = Text("Pale");
        text.Foreground = new SolidColorBrush(Color.Parse("#AAAAAA"));

        LayoutFinding finding = Assert.Single(Find(new StackPanel { Children = { text } }));

        Assert.Equal(LayoutRule.LowContrast, finding.Rule);
        Assert.Contains("2.3:1", finding.Message, StringComparison.Ordinal);
        Assert.Contains("4.5:1", finding.Message, StringComparison.Ordinal);
    }

    // #949494 on white is 3.0:1. A large text needs 3:1, a normal text needs 4.5:1.
    [AvaloniaTheory]
    [InlineData(24, 0)]
    [InlineData(14, 1)]
    public void Find_ALargeText_NeedsLessContrast(double fontSize, int expected)
    {
        TextBlock text = Text("Pale");
        text.FontSize = fontSize;
        text.Foreground = new SolidColorBrush(Color.Parse("#949494"));

        Assert.Equal(expected, Find(new StackPanel { Children = { text } }).Count);
    }

    [AvaloniaFact]
    public void Find_UsesTheNearestBackgroundAndTheOpacityForTheContrast()
    {
        TextBlock white = Text("White");
        white.Foreground = Brushes.White;
        TextBlock faded = Text("Faded");
        faded.Opacity = 0.3;
        StackPanel view = new() { Children = { new Border { Background = Brushes.Black, Child = white }, faded } };

        LayoutFinding finding = Assert.Single(Find(view));

        Assert.Equal(LayoutRule.LowContrast, finding.Rule);
        Assert.Equal("Faded", finding.Text);
    }

    // The colors below the text are not known, or the rule does not apply to it.
    [AvaloniaFact]
    public void Find_ATextOnAGradientOrInADisabledControl_GivesNoFinding()
    {
        LinearGradientBrush gradient = new()
        {
            GradientStops = { new GradientStop(Colors.White, 0), new GradientStop(Colors.Gray, 1) },
        };
        TextBlock onGradient = Text("Pale");
        onGradient.Foreground = Brushes.LightGray;
        TextBlock disabled = Text("Disabled");
        disabled.Foreground = Brushes.LightGray;
        disabled.IsEnabled = false;

        Assert.Empty(Find(new StackPanel { Children = { new Border { Background = gradient, Child = onGradient }, disabled } }));
    }

    [AvaloniaFact]
    public void Find_ASmallButton_GivesSmallTarget()
    {
        Button button = new() { Name = "btnClose", Width = 16, Height = 16, MinWidth = 0, MinHeight = 0 };

        LayoutFinding finding = Assert.Single(Find(new StackPanel { Children = { button } }));

        Assert.Equal(LayoutRule.SmallTarget, finding.Rule);
        Assert.Equal("Button#btnClose", finding.Element);
        Assert.Contains("24", finding.Message, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public void Find_TwoScreensThatScrollSeparately_GivesNoFindingForTheHiddenScreen()
    {
        Panel view = new() { Children = { LongScreen(Text("Lower")), LongScreen(Text("Upper")) } };

        Assert.Empty(Find(view));
    }

    [AvaloniaFact]
    public void Find_TwoTextsAtTheSamePlaceInAScrollArea_GivesOverlappingText()
    {
        Border view = LongScreen(new Panel { Children = { Text("First"), Text("Second") } });

        Assert.Equal(LayoutRule.OverlappingText, Assert.Single(Find(view)).Rule);
    }

    [AvaloniaFact]
    public void Find_AFaintTextThatTheUserMustScrollTo_GivesLowContrast()
    {
        TextBlock text = Text("Faint");
        text.Foreground = Brushes.LightGray;

        Assert.Equal(LayoutRule.LowContrast, Assert.Single(Find(LongScreen(text))).Rule);
    }

    [AvaloniaFact]
    public void Find_AScrollAreaWithNothingToScroll_GivesOutsideViewForTheContentBelowTheWindow()
    {
        // The panel gives the scroll area its full height. Thus the user cannot scroll it.
        Button button = new() { Content = "Save", Width = 80, Height = 32 };
        StackPanel view = new()
        {
            Children = { new ScrollViewer { Content = new StackPanel { Children = { new Border { Height = 1000 }, button } } } },
        };

        Assert.Equal(LayoutRule.OutsideView, Assert.Single(Find(view)).Rule);
    }

    [AvaloniaFact]
    public void Find_AScrolledArea_GivesNoFindingForTheContentAboveIt()
    {
        ScrollViewer view = new()
        {
            Content = new StackPanel { Children = { Text("Start"), new Border { Height = 1000 }, Text("End") } },
            Offset = new Vector(0, 500),
        };

        Assert.Empty(Find(view));
    }

    [AvaloniaFact]
    public void Find_AWrappedRunThatIsHigherThanItsSpace_GivesCutText()
    {
        TextBlock text = Text(string.Empty);
        text.Inlines = [new Run(LongText)];
        text.TextWrapping = TextWrapping.Wrap;
        text.Width = 100;
        text.Height = 20;

        Assert.Equal(LayoutRule.CutText, Assert.Single(Find(new StackPanel { Children = { text } })).Rule);
    }

    [AvaloniaFact]
    public void Find_AFaintRun_GivesLowContrast()
    {
        TextBlock text = Text(string.Empty);
        text.Inlines = [new Run("Good "), new Run("Faint") { Foreground = Brushes.LightGray }];

        Assert.Equal(LayoutRule.LowContrast, Assert.Single(Find(new StackPanel { Children = { text } })).Rule);
    }

    [AvaloniaFact]
    public void Find_AFaintTextWhoseRunsHaveAGoodColor_GivesNoFinding()
    {
        TextBlock text = Text(string.Empty);
        text.Foreground = Brushes.LightGray;
        text.Inlines = [new Run("Good") { Foreground = Brushes.Black }];

        Assert.Empty(Find(new StackPanel { Children = { text } }));
    }

    [AvaloniaFact]
    public void Find_ATextBelowAPanelWithAGradient_GivesNoFinding()
    {
        LinearGradientBrush gradient = new() { GradientStops = { new(Colors.White, 0), new(Colors.Silver, 1) } };
        TextBlock hidden = Text("Page");
        hidden.Foreground = Brushes.LightGray;
        Panel view = new() { Children = { hidden, new Border { Background = gradient, Child = Text("Dialog") } } };

        Assert.Empty(Find(view));
    }

    [AvaloniaFact]
    public void Find_ATextThatAViewboxMakesLarge_NeedsTheContrastOfALargeText()
    {
        TextBlock text = Text("Large");
        text.Foreground = new SolidColorBrush(Color.FromRgb(0x80, 0x80, 0x80));

        Assert.Equal(LayoutRule.LowContrast, Assert.Single(Find(new StackPanel { Children = { text } })).Rule);
        Assert.Empty(Find(new Viewbox { Child = new Border { Width = 60, Child = Detach(text) } }));
    }

    [AvaloniaFact]
    public void Find_ATextWithATab_GivesALineWithoutAnExtraField()
    {
        TextBlock text = Text("a\tb and much more text");
        text.Width = 20;

        string line = Assert.Single(Find(new StackPanel { Children = { text } })).ToLine();

        Assert.Equal(5, line.Split('\t').Length);
    }

    [AvaloniaFact]
    public void Find_TwoTextsAtTheSamePlaceBelowAnOpaquePanel_GivesNoFinding()
    {
        Panel view = new() { Children = { Text("First"), Text("Second"), new Border { Background = Brushes.White } } };

        Assert.Empty(Find(view));
    }

    // The second line is short. The other text is beside it.
    [AvaloniaTheory]
    [InlineData(80, 0)]
    [InlineData(0, 1)]
    public void Find_ATextBesideAShortLine_GivesAFindingOnlyOnTheLine(double left, int count)
    {
        TextBlock lines = Text("A long first line\nEnd");
        lines.LineHeight = 20;
        TextBlock beside = Text("Side");
        Canvas.SetLeft(beside, left);
        Canvas.SetTop(beside, 22);

        Assert.Equal(count, Find(new Canvas { Children = { lines, beside } }).Count);
    }

    [AvaloniaTheory]
    [InlineData(0x77, 1)]
    [InlineData(0x76, 0)]
    public void Find_AGrayTextOnWhite_FollowsTheLimitOfWcag(byte gray, int count)
    {
        TextBlock text = Text("Gray");
        text.Foreground = new SolidColorBrush(Color.FromRgb(gray, gray, gray));

        Assert.Equal(count, Find(new StackPanel { Children = { text } }).Count);
    }

    [AvaloniaTheory]
    [InlineData(23, 1)]
    [InlineData(24, 0)]
    public void Find_AButtonNearTheSmallestTarget_FollowsTheLimitOfWcag(double width, int count)
    {
        Button button = new() { Width = width, Height = 24, MinWidth = 0, MinHeight = 0 };

        Assert.Equal(count, Find(new StackPanel { Children = { button } }).Count);
    }

    [AvaloniaFact]
    public void Find_TwoLongTextsThatShareOneLine_GivesOverlappingText()
    {
        TextBlock first = Text("One\nTwo\nThree\nFour\nFive");
        TextBlock second = Text("Six\nSeven\nEight\nNine\nTen");
        first.LineHeight = 20;
        second.LineHeight = 20;
        Canvas.SetTop(second, 80);

        Assert.Equal(LayoutRule.OverlappingText, Assert.Single(Find(new Canvas { Children = { first, second } })).Rule);
    }

    // A footer hides the faint second line.
    [AvaloniaTheory]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    public void Find_AFaintLineBelowAnOpaqueFooter_GivesNoFinding(bool hasFooter, int count)
    {
        TextBlock text = Text(string.Empty);
        text.LineHeight = 20;
        text.Inlines = [new Run("Good"), new LineBreak(), new Run("Faint") { Foreground = Brushes.LightGray }];
        Border footer = new() { Background = Brushes.White, Width = 200, Height = 40, IsVisible = hasFooter };
        Canvas.SetTop(footer, 20);

        Assert.Equal(count, Find(new Canvas { Children = { text, footer } }).Count);
    }

    // The panel hides only the faint end of the line.
    [AvaloniaTheory]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    public void Find_AFaintEndOfALineBelowAnOpaquePanel_GivesNoFinding(bool hasPanel, int count)
    {
        TextBlock text = Text(string.Empty);
        text.Inlines = [new Run("Good text "), new Run("Faint") { Foreground = Brushes.LightGray }];
        TextBlock start = Text("Good text");
        start.Measure(Size.Infinity);
        Border panel = new() { Background = Brushes.White, Width = 200, Height = 40, IsVisible = hasPanel };
        Canvas.SetLeft(panel, start.DesiredSize.Width);

        Assert.Equal(count, Find(new Canvas { Children = { text, panel } }).Count);
    }

    // The picture shows the button 40 from the left edge of the view, in each direction.
    [AvaloniaTheory]
    [InlineData(FlowDirection.LeftToRight, 40)]
    [InlineData(FlowDirection.RightToLeft, ViewWidth - 40 - 10)]
    public void Find_InAViewWithADirection_GivesThePlaceFromTheLeftOfThePicture(FlowDirection direction, double left)
    {
        Button button = new() { Width = 10, Height = 10, MinWidth = 0, MinHeight = 0 };
        Canvas.SetLeft(button, left);

        LayoutFinding finding = Assert.Single(Find(new Canvas { FlowDirection = direction, Children = { button } }));

        Assert.Equal(LayoutRule.SmallTarget, finding.Rule);
        Assert.Equal(40, finding.X);
    }

    private static TextBlock Detach(TextBlock text)
    {
        ((Panel)text.Parent!).Children.Clear();
        return text;
    }

    private static Border LongScreen(Control end) =>
        new()
        {
            Background = Brushes.White,
            Child = new ScrollViewer { Content = new StackPanel { Children = { new Border { Height = 1000 }, end } } },
        };

    private static TextBlock Text(string text) => new() { Text = text, FontSize = 14, Foreground = Brushes.Black };

    private static IReadOnlyList<LayoutFinding> Find(Control view)
    {
        // A ScrollViewer has no scroll area without the template of a theme, and the test app has no theme.
        // The window finds the control themes when it gets its content, so the theme is first.
        FluentTheme theme = [];
        Application.Current!.Styles.Add(theme);
        try
        {
            Border scope = new() { Background = Brushes.White, Child = view };
            Window window = new() { Width = ViewWidth, Height = ViewHeight, Content = scope };
            window.Show();
            IReadOnlyList<LayoutFinding> findings = LayoutCheck.Find(scope, view, new Rect(scope.Bounds.Size));
            window.Close();
            return findings;
        }
        finally
        {
            _ = Application.Current.Styles.Remove(theme);
        }
    }
}
