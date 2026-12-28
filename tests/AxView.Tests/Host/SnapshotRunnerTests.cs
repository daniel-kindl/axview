extern alias host;

using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

using AxView.Tests.Fixtures;

using host::AxView.Host.Rendering;
using host::AxView.Host.Startup;
using host::AxView.Host.UI;
using host::AxView.Protocol;

namespace AxView.Tests.Host;

public sealed class SnapshotRunnerTests
{
    private const string AvaloniaXmlns = "xmlns=\"https://github.com/avaloniaui\"";

    private const string CutTextView =
        $"""<TextBlock {AvaloniaXmlns} xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Name="lblCut" Width="20" Text="A long text" />""";

    private const string StateView =
        $"""
        <Panel {AvaloniaXmlns} xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
          <Panel.Styles>
            <Style Selector="Border.target"><Setter Property="Background" Value="Blue" /></Style>
            <Style Selector="Border.target:pointerover"><Setter Property="Background" Value="Red" /></Style>
            <Style Selector="Label:pointerover"><Setter Property="Opacity" Value="0" /></Style>
          </Panel.Styles>
          <Border x:Name="target" Classes="target" Width="80" Height="40" />
          <Label Content="Save" VerticalAlignment="Top">
            <Label.Template><ControlTemplate><TextBlock Text="Save" /></ControlTemplate></Label.Template>
          </Label>
        </Panel>
        """;

    [AvaloniaFact]
    public async Task RunAsync_SnapshotWithACheckOfABadLayout_GivesChecksFailedAndWritesTheFindingsAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Cut.axaml", CutTextView);
        string png = Path.Combine(dir.Path, "cut.png");
        string report = Path.Combine(dir.Path, "report.json");
        HostOptions options = Options(dir, file) with { SnapshotPath = png, ReportPath = report, ChecksLayout = true };

        ExitReason reason = await Runner(dir).RunAsync(options);

        Assert.Equal(ExitReason.ChecksFailed, reason);
        Assert.True(File.Exists(png));
        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(report));
        Assert.Equal("ChecksFailed", document.RootElement.GetProperty("ExitReason").GetString());
        JsonElement finding = Assert.Single(document.RootElement.GetProperty("Findings").EnumerateArray());
        Assert.Equal("CutText", finding.GetProperty("Rule").GetString());
        Assert.Equal("TextBlock#lblCut", finding.GetProperty("Element").GetString());
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotOfABadLayoutWithoutACheck_GivesOkAndNoFindingsAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Cut.axaml", CutTextView);

        JsonElement report = await SaveReportAsync(dir, file, ExitReason.Ok);

        Assert.False(report.TryGetProperty("Findings", out _));
    }

    // The preview size is the limit, also when the view asks for more.
    [AvaloniaFact]
    public async Task RunAsync_SnapshotWithACheckAndASize_FindsWhatDoesNotFitTheSizeAsync()
    {
        using TempDir dir = new();
        string file = dir.Write(
            "Views/Wide.axaml",
            $"""<Canvas {AvaloniaXmlns}><Button Canvas.Left="450" Width="100" Height="40" /></Canvas>""");
        HostOptions options = Options(dir, file) with { SnapshotPath = Path.Combine(dir.Path, "wide.png"), ChecksLayout = true };

        ExitReason fit = await Runner(dir).RunAsync(options);
        ExitReason small = await Runner(dir).RunAsync(options with { Size = PreviewSize.Parse("500x300") });

        Assert.Equal(ExitReason.Ok, fit);
        Assert.Equal(ExitReason.ChecksFailed, small);
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotAllWithACheck_WritesALineForEachFindingBelowItsFileAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Cut.axaml", CutTextView);
        _ = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        string output = Path.Combine(dir.Path, "out");

        ExitReason reason = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotAllDirectory = output, ChecksLayout = true });

        Assert.Equal(ExitReason.ChecksFailed, reason);
        string[] summary = await File.ReadAllLinesAsync(Path.Combine(output, "summary.txt"));
        Assert.Equal("ok\tViews/Cut.axaml", summary[0]);
        Assert.StartsWith("check\tViews/Cut.axaml\tCutText\tTextBlock#lblCut", summary[1], StringComparison.Ordinal);
        Assert.Equal(["ok\tViews/Hello.axaml", "ok\t(control gallery)"], summary[2..]);
    }

    [AvaloniaTheory]
    [InlineData("target")]
    [InlineData("Save")]
    public async Task RunAsync_SnapshotWithAState_ShowsTheElementInTheStateAsync(string element)
    {
        using TempDir dir = new();
        string file = dir.Write("Views/State.axaml", StateView);
        string normal = Path.Combine(dir.Path, "normal.png");
        string over = Path.Combine(dir.Path, "over.png");
        string tree = Path.Combine(dir.Path, "tree.json");
        HostOptions options = Options(dir, file) with { SnapshotPath = over, State = new StateRequest(ElementState.PointerOver, element), TreePath = tree };

        ExitReason normalReason = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotPath = normal });
        ExitReason overReason = await Runner(dir).RunAsync(options);

        Assert.Equal(ExitReason.Ok, normalReason);
        Assert.Equal(ExitReason.Ok, overReason);
        Assert.NotNull(SnapshotComparison.Compare(normal, over));
        Assert.Contains(":pointerover", await File.ReadAllTextAsync(tree), StringComparison.Ordinal);
    }

    [AvaloniaTheory]
    [InlineData("TextBox")]
    [InlineData("TextBlock")]
    public async Task RunAsync_SnapshotWithAState_FindsAnElementByItsTextPropertyAsync(string type)
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Text.axaml", $"""<StackPanel {AvaloniaXmlns}><{type} Text="Ada" /></StackPanel>""");
        string tree = Path.Combine(dir.Path, "tree.json");
        HostOptions options = Options(dir, file) with
        {
            SnapshotPath = Path.Combine(dir.Path, "text.png"),
            TreePath = tree,
            State = new StateRequest(ElementState.PointerOver, "Ada"),
        };

        ExitReason reason = await Runner(dir).RunAsync(options);

        Assert.Equal(ExitReason.Ok, reason);
        Assert.Contains(":pointerover", await File.ReadAllTextAsync(tree), StringComparison.Ordinal);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ElementSearch_ByTheTextInAButton_GivesTheButton(bool isFocusable)
    {
        Button button = new() { Focusable = isFocusable, Content = new StackPanel { Children = { new TextBlock { Text = "Save" } } } };
        TextBlock title = new() { Text = "Title" };
        Window window = new() { Content = new StackPanel { Children = { title, button } } };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Control? save = ElementSearch.Find(window, "Save");
        Control? plain = ElementSearch.Find(window, "Title");
        window.Close();

        Assert.Same(button, save);
        Assert.Same(button, ElementSearch.Find(button, "Save"));
        Assert.Same(title, plain);
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotWithAStateOfAnUnknownElement_GivesTheNamesOfTheViewAndNoPngAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/State.axaml", StateView);
        string png = Path.Combine(dir.Path, "state.png");
        string report = Path.Combine(dir.Path, "report.json");
        HostOptions options = Options(dir, file) with
        {
            SnapshotPath = png,
            ReportPath = report,
            State = new StateRequest(ElementState.Pressed, "btnMissing"),
        };

        ExitReason reason = await Runner(dir).RunAsync(options);

        Assert.Equal(ExitReason.RenderFailed, reason);
        Assert.False(File.Exists(png));
        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(report));
        string error = document.RootElement.GetProperty("Error").GetString()!;
        Assert.Contains("'btnMissing'", error, StringComparison.Ordinal);
        Assert.Contains("target", error, StringComparison.Ordinal);
    }

    [Fact]
    public void ElementState_HasOnlyStatesOfTheGallery() =>
        Assert.Empty(Enum.GetNames<ElementState>().Except(Enum.GetNames<GalleryState>()));

    [AvaloniaFact]
    public async Task RunAsync_SnapshotThatLooksLikeItsSavedPicture_GivesOkAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        string saved = Path.Combine(dir.Path, "saved.png");
        _ = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotPath = saved });

        ExitReason reason = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotPath = Path.Combine(dir.Path, "new.png"), ComparePath = saved });

        Assert.Equal(ExitReason.Ok, reason);
    }

    // The settle time changes from run to run, for example on a slow computer.
    [AvaloniaFact]
    public async Task RunAsync_ViewWithAnEndlessAnimation_LooksTheSameAfterEachSettleTimeAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Busy.axaml", AnimatedView("INFINITE", "Width", "10", "300"));
        string saved = Path.Combine(dir.Path, "saved.png");
        _ = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotPath = saved });

        ExitReason reason = await Runner(dir, TimeSpan.FromMilliseconds(300))
            .RunAsync(Options(dir, file) with { SnapshotPath = Path.Combine(dir.Path, "new.png"), ComparePath = saved });

        Assert.Equal(ExitReason.Ok, reason);
    }

    [AvaloniaFact]
    public async Task RunAsync_ViewWithAnEntranceAnimation_ShowsItsEndAsync()
    {
        using TempDir dir = new();
        string plain = dir.Write("Views/Plain.axaml", $"""<Border {AvaloniaXmlns} Background="Black" />""");
        string entrance = dir.Write("Views/Entrance.axaml", AnimatedView("1", "Opacity", "0", "1"));
        string saved = Path.Combine(dir.Path, "saved.png");
        _ = await Runner(dir).RunAsync(Options(dir, plain) with { SnapshotPath = saved });

        ExitReason reason = await Runner(dir).RunAsync(
            Options(dir, entrance) with { SnapshotPath = Path.Combine(dir.Path, "new.png"), ComparePath = saved });

        Assert.Equal(ExitReason.Ok, reason);
    }

    // The exit code tells the difference, not the layout problem. The report has both.
    [AvaloniaFact]
    public async Task RunAsync_SnapshotThatChanged_GivesComparisonFailedAndReportsTheDifferenceAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Cut.axaml", CutTextView);
        string saved = Path.Combine(dir.Path, "saved.png");
        string report = Path.Combine(dir.Path, "report.json");
        _ = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotPath = saved });
        _ = dir.Write("Views/Cut.axaml", CutTextView.Replace("A long", "B long", StringComparison.Ordinal));
        HostOptions options = Options(dir, file) with
        {
            SnapshotPath = Path.Combine(dir.Path, "new.png"),
            ComparePath = saved,
            ReportPath = report,
            ChecksLayout = true,
        };

        ExitReason reason = await Runner(dir).RunAsync(options);

        Assert.Equal(ExitReason.ComparisonFailed, reason);
        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(report));
        Assert.Equal("ComparisonFailed", document.RootElement.GetProperty("ExitReason").GetString());
        _ = Assert.Single(document.RootElement.GetProperty("Findings").EnumerateArray());
        JsonElement difference = document.RootElement.GetProperty("Difference");
        Assert.Equal(saved, difference.GetProperty("SavedFile").GetString());
        Assert.True(File.Exists(difference.GetProperty("Picture").GetString()));
        Assert.Contains("pixels are different", difference.GetProperty("Message").GetString(), StringComparison.Ordinal);
    }

    // A failed view has no good picture. Thus it has no comparison.
    [AvaloniaFact]
    public async Task RunAsync_BrokenViewWithAComparison_GivesRenderFailedAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Broken.axaml", "<TextBlock");
        HostOptions options = Options(dir, file) with { SnapshotPath = Path.Combine(dir.Path, "new.png"), ComparePath = Path.Combine(dir.Path, "none.png") };

        Assert.Equal(ExitReason.RenderFailed, await Runner(dir).RunAsync(options));
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotAllWithAComparison_WritesALineForEachDifferenceAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        string changed = dir.Write("Views/Title.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Old" />""");
        string saved = Path.Combine(dir.Path, "saved");
        string output = Path.Combine(dir.Path, "out");
        _ = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotAllDirectory = saved });
        await File.WriteAllTextAsync(changed, $"""<TextBlock {AvaloniaXmlns} Text="New" />""");
        _ = dir.Write("Views/Added.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Added" />""");

        ExitReason reason = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotAllDirectory = output, ComparePath = saved });

        Assert.Equal(ExitReason.ComparisonFailed, reason);
        string[] summary = await File.ReadAllLinesAsync(Path.Combine(output, "summary.txt"));
        Assert.Equal("ok\tViews/Added.axaml", summary[0]);
        Assert.StartsWith("diff\tViews/Added.axaml\tThere is no saved picture", summary[1], StringComparison.Ordinal);
        Assert.Equal(["ok\tViews/Hello.axaml", "ok\tViews/Title.axaml"], summary[2..4]);
        Assert.StartsWith("diff\tViews/Title.axaml\t", summary[4], StringComparison.Ordinal);
        Assert.Equal(["ok\t(control gallery)"], summary[5..]);
        Assert.True(File.Exists(Path.Combine(output, "Views", "Title.diff.png")));
        Assert.False(File.Exists(Path.Combine(output, "Views", "Hello.diff.png")));
    }

    // The render error is worse than the missing saved pictures of the other files.
    [AvaloniaFact]
    public async Task RunAsync_SnapshotAllWithABrokenFileAndADifference_GivesRenderFailedAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Broken.axaml", "<TextBlock");
        _ = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        string output = Path.Combine(dir.Path, "out");

        ExitReason reason = await Runner(dir).RunAsync(
            Options(dir, file) with { SnapshotAllDirectory = output, ComparePath = Path.Combine(dir.Path, "none") });

        Assert.Equal(ExitReason.RenderFailed, reason);
        string summary = await File.ReadAllTextAsync(Path.Combine(output, "summary.txt"));
        Assert.Contains("diff\tViews/Hello.axaml", summary, StringComparison.Ordinal);
        Assert.DoesNotContain("diff\tViews/Broken.axaml", summary, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public async Task RunAsync_ADifferenceInOneVariant_GivesComparisonFailedAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        HostOptions options = Options(dir, file) with { SnapshotAllDirectory = Path.Combine(dir.Path, "saved"), Variants = "500x300,200x100" };
        _ = await Runner(dir).RunAsync(options);
        File.Delete(Path.Combine(dir.Path, "saved", "500x300", "Views", "Hello.png"));

        ExitReason reason = await Runner(dir).RunAsync(
            options with { SnapshotAllDirectory = Path.Combine(dir.Path, "out"), ComparePath = Path.Combine(dir.Path, "saved") });

        Assert.Equal(ExitReason.ComparisonFailed, reason);
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotWithVariants_WritesAPngOfEachVariantAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        HostOptions options = Options(dir, file) with { SnapshotPath = Path.Combine(dir.Path, "hello.png"), Variants = "500x300-Light,200x100-Dark" };

        ExitReason reason = await Runner(dir).RunAsync(options);

        Assert.Equal(ExitReason.Ok, reason);
        Assert.False(File.Exists(Path.Combine(dir.Path, "hello.png")));
        using Bitmap large = new(Path.Combine(dir.Path, "hello.500x300-Light.png"));
        using Bitmap small = new(Path.Combine(dir.Path, "hello.200x100-Dark.png"));
        Assert.Equal(new PixelSize(500, 300), large.PixelSize);
        Assert.Equal(new PixelSize(200, 100), small.PixelSize);
    }

    // The view fits only the first size. The good second variant does not hide the problem of the first one, and the other way round.
    [AvaloniaTheory]
    [InlineData("500x300,200x100")]
    [InlineData("200x100,500x300")]
    public async Task RunAsync_VariantsWithAProblemInOneOfThem_GivesChecksFailedAsync(string variants)
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Wide.axaml", $"""<Canvas {AvaloniaXmlns}><Button Canvas.Left="250" Width="100" Height="40" /></Canvas>""");
        HostOptions options =
            Options(dir, file) with { SnapshotPath = Path.Combine(dir.Path, "wide.png"), Variants = variants, ChecksLayout = true };

        Assert.Equal(ExitReason.ChecksFailed, await Runner(dir).RunAsync(options));
    }

    [AvaloniaFact]
    public async Task RunAsync_VariantsOfABrokenView_GivesRenderFailedAndReportsEachVariantAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Broken.axaml", "<TextBlock");
        HostOptions options = Options(dir, file) with
        {
            SnapshotPath = Path.Combine(dir.Path, "broken.png"),
            ReportPath = Path.Combine(dir.Path, "report.json"),
            Variants = "Light,Dark",
        };

        ExitReason reason = await Runner(dir).RunAsync(options);

        Assert.Equal(ExitReason.RenderFailed, reason);
        foreach (string variant in new[] { "Light", "Dark" })
        {
            string report = await File.ReadAllTextAsync(Path.Combine(dir.Path, $"report.{variant}.json"));
            Assert.Contains("RenderFailed", report, StringComparison.Ordinal);
        }
    }

    // A file has the name of the folder that the first variant needs.
    [AvaloniaFact]
    public async Task RunAsync_AVariantThatCannotPrepareItsSnapshot_DoesNotStopTheNextOneAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        string output = Path.Combine(dir.Path, "out");
        _ = dir.Write("out/Light/Views");

        ExitReason reason = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotAllDirectory = output, Variants = "Light,Dark" });

        Assert.Equal(ExitReason.RenderFailed, reason);
        string summary = await File.ReadAllTextAsync(Path.Combine(output, "Light", "summary.txt"));
        Assert.StartsWith("FAIL\tViews/Hello.axaml", summary, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(output, "Dark", "Views", "Hello.png")));
    }

    [AvaloniaFact]
    public async Task RunAsync_VariantsWithAnUnknownViewModel_GivesBadArgumentsAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        HostOptions options = Options(dir, file) with
        {
            SnapshotPath = Path.Combine(dir.Path, "hello.png"),
            ViewModelName = "Ui.NoSuchViewModel",
            Variants = "Light,Dark",
        };

        Assert.Equal(ExitReason.BadArguments, await Runner(dir).RunAsync(options));
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotWithCultures_GivesTheAppEachCultureAndItsDirectionAsync()
    {
        using TempDir dir = new();
        string file = dir.Write(
            "Views/Culture.axaml",
            $$$"""
            <StackPanel {{{AvaloniaXmlns}}} xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:g="clr-namespace:System.Globalization;assembly=System.Runtime" xmlns:f="using:AxView.Tests.Fixtures">
              <TextBlock Text="{Binding Name, Source={x:Static g:CultureInfo.CurrentUICulture}}" />
              <TextBlock Text="{Binding Name, Source={x:Static g:CultureInfo.CurrentCulture}}" />
              <TextBlock Text="{Binding $self.FlowDirection}" />
              <f:ThreadCultureText />
            </StackPanel>
            """);
        HostOptions options = Options(dir, file) with
        {
            SnapshotPath = Path.Combine(dir.Path, "culture.png"),
            TreePath = Path.Combine(dir.Path, "tree.json"),
            Variants = "/ar,/cs-CZ",
        };

        ExitReason reason = await Runner(dir).RunAsync(options);

        Assert.Equal(ExitReason.Ok, reason);
        Assert.Equal(["ar", "ar", "RightToLeft", "ar ar"], await TextsAsync("ar"));
        Assert.Equal(["cs-CZ", "cs-CZ", "LeftToRight", "cs-CZ cs-CZ"], await TextsAsync("cs-CZ"));
        Assert.Null(CultureInfo.DefaultThreadCurrentUICulture);

        async Task<IEnumerable<string?>> TextsAsync(string culture)
        {
            using JsonDocument tree = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(dir.Path, $"tree.{culture}.json")));
            return [.. tree.RootElement.GetProperty("Children").EnumerateArray().Select(child => child.GetProperty("Text").GetString())];
        }
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotAllWithVariants_WritesAFolderForEachVariantAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        string output = Path.Combine(dir.Path, "out");

        ExitReason reason = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotAllDirectory = output, Variants = "Phone,300x200" });

        Assert.Equal(ExitReason.Ok, reason);
        foreach (string variant in new[] { "Phone", "300x200" })
        {
            Assert.True(File.Exists(Path.Combine(output, variant, "Views", "Hello.png")));
            Assert.True(File.Exists(Path.Combine(output, variant, "summary.txt")));
        }
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotAllWithACheckAndABrokenFile_GivesRenderFailedAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Broken.axaml", "<TextBlock");
        _ = dir.Write("Views/Cut.axaml", CutTextView);
        HostOptions options = Options(dir, file) with { SnapshotAllDirectory = Path.Combine(dir.Path, "out"), ChecksLayout = true };

        Assert.Equal(ExitReason.RenderFailed, await Runner(dir).RunAsync(options));
    }

    // The view has no background. The background comes from the window theme of the app.
    [AvaloniaFact]
    public async Task RunAsync_SnapshotWithACheckOfAFaintText_GivesChecksFailedAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Faint.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Faint" Foreground="#80808080" />""");
        HostOptions options = Options(dir, file) with { SnapshotPath = Path.Combine(dir.Path, "faint.png"), ChecksLayout = true };
        AppStylesCopy styles = AppStylesCopy.None;
        styles.Styles.Add(new FluentTheme());
        SnapshotRunner runner = new(ProjectSet.Load(Options(dir, string.Empty)), DesignServices.None, () => styles, TimeSpan.Zero);

        Assert.Equal(ExitReason.ChecksFailed, await runner.RunAsync(options));
    }

    [AvaloniaFact]
    public async Task RunAsync_Snapshot_WritesThePngOfTheFileAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        string png = Path.Combine(dir.Path, "hello.png");

        ExitReason reason = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotPath = png });

        Assert.Equal(ExitReason.Ok, reason);
        Assert.True(File.Exists(png));
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotWithASize_WritesAPngOfThatSizeAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        string png = Path.Combine(dir.Path, "hello.png");
        HostOptions options =
            Options(dir, file) with { SnapshotPath = png, Size = PreviewSize.Parse("500x300"), Theme = PreviewTheme.Dark };

        ExitReason reason = await Runner(dir).RunAsync(options);

        Assert.Equal(ExitReason.Ok, reason);
        using Bitmap bitmap = new(png);
        Assert.Equal(new PixelSize(500, 300), bitmap.PixelSize);
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotWithFitsContent_WritesAPngOfTheContentSizeAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Card.axaml", $"""<Border {AvaloniaXmlns} Width="120" Height="80" />""");
        string png = Path.Combine(dir.Path, "card.png");
        HostOptions options = Options(dir, file) with { SnapshotPath = png, FitsContent = true };

        ExitReason reason = await Runner(dir).RunAsync(options);

        Assert.Equal(ExitReason.Ok, reason);
        using Bitmap bitmap = new(png);
        Assert.Equal(new PixelSize(120, 80), bitmap.PixelSize);
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotAllWithASize_WritesPngsOfThatSizeAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        string output = Path.Combine(dir.Path, "out");
        HostOptions options = Options(dir, file) with { SnapshotAllDirectory = output, Size = PreviewSize.Parse("500x300") };

        _ = await Runner(dir).RunAsync(options);

        using Bitmap bitmap = new(Path.Combine(output, "Views", "Hello.png"));
        Assert.Equal(new PixelSize(500, 300), bitmap.PixelSize);
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotWithATree_WritesTheTreeOfTheViewAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        string tree = Path.Combine(dir.Path, "out", "tree.json");
        HostOptions options = Options(dir, file) with { SnapshotPath = Path.Combine(dir.Path, "hello.png"), TreePath = tree };

        ExitReason reason = await Runner(dir).RunAsync(options);

        Assert.Equal(ExitReason.Ok, reason);
        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(tree));
        Assert.Equal("TextBlock", document.RootElement.GetProperty("Type").GetString());
        Assert.Equal("Hello", document.RootElement.GetProperty("Text").GetString());
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotOfABrokenFileWithATree_WritesNoTreeAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Broken.axaml", "<TextBlock");
        string tree = Path.Combine(dir.Path, "tree.json");
        HostOptions options = Options(dir, file) with { SnapshotPath = Path.Combine(dir.Path, "broken.png"), TreePath = tree };

        ExitReason reason = await Runner(dir).RunAsync(options);

        Assert.Equal(ExitReason.RenderFailed, reason);
        Assert.False(File.Exists(tree));
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotWithAReport_WritesTheExitReasonAndTheLoadTimeAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");

        JsonElement report = await SaveReportAsync(dir, file, ExitReason.Ok);

        Assert.Equal(file, report.GetProperty("File").GetString());
        Assert.Equal("Ok", report.GetProperty("ExitReason").GetString());
        Assert.True(report.GetProperty("LoadMilliseconds").GetDouble() >= 0);
        Assert.False(report.TryGetProperty("Error", out _));
        Assert.Empty(report.GetProperty("Log").EnumerateArray());
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotOfABrokenFileWithAReport_WritesTheErrorAndItsLineAsync()
    {
        using TempDir dir = new();
        string file = dir.Write(
            "Views/Broken.axaml",
            $"""
            <TextBlock {AvaloniaXmlns}>
              <Broken
            """);

        JsonElement report = await SaveReportAsync(dir, file, ExitReason.RenderFailed);

        Assert.Equal("RenderFailed", report.GetProperty("ExitReason").GetString());
        Assert.False(string.IsNullOrEmpty(report.GetProperty("Error").GetString()));
        Assert.Equal(2, report.GetProperty("Line").GetInt32());
        Assert.True(report.GetProperty("Column").GetInt32() > 0);
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotWithABindingError_WritesTheBindingErrorToTheReportAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $$"""<TextBlock {{AvaloniaXmlns}} Text="{Binding Missing}" />""");

        JsonElement report = await SaveReportAsync(dir, file, ExitReason.Ok, typeof(FixtureViewModel).FullName);

        JsonElement entry = Assert.Single(
            report.GetProperty("Log").EnumerateArray(), item => item.GetProperty("Area").GetString() == "Binding");
        Assert.Contains("Missing", entry.GetProperty("Message").GetString(), StringComparison.Ordinal);
        Assert.Equal("TextBlock", entry.GetProperty("Source").GetString());
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotWithAnUnknownViewModelAndAReport_WritesBadArgumentsAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");

        JsonElement report = await SaveReportAsync(dir, file, ExitReason.BadArguments, "Unknown.ViewModel");

        Assert.Equal("BadArguments", report.GetProperty("ExitReason").GetString());
        Assert.Contains("Unknown.ViewModel", report.GetProperty("Error").GetString(), StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotOfABrokenFile_GivesRenderFailedAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Broken.axaml", "<TextBlock");
        string png = Path.Combine(dir.Path, "broken.png");

        ExitReason reason = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotPath = png });

        Assert.Equal(ExitReason.RenderFailed, reason);
        Assert.True(File.Exists(png));
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotWithAViewModel_GivesOkAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        string png = Path.Combine(dir.Path, "hello.png");
        HostOptions options = Options(dir, file) with { SnapshotPath = png, ViewModelName = typeof(FixtureViewModel).FullName };

        ExitReason reason = await Runner(dir).RunAsync(options);

        Assert.Equal(ExitReason.Ok, reason);
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotWithAnUnknownViewModel_GivesBadArgumentsAndNoPngAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        string png = Path.Combine(dir.Path, "hello.png");
        HostOptions options = Options(dir, file) with { SnapshotPath = png, ViewModelName = "Unknown.ViewModel" };

        ExitReason reason = await Runner(dir).RunAsync(options);

        Assert.Equal(ExitReason.BadArguments, reason);
        Assert.False(File.Exists(png));
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotAll_WritesASummaryLinePerFileAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        _ = dir.Write("Views/Sub/World.axaml", $"""<TextBlock {AvaloniaXmlns} Text="World" />""");
        string output = Path.Combine(dir.Path, "out");

        ExitReason reason = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotAllDirectory = output });

        Assert.Equal(ExitReason.Ok, reason);
        Assert.Equal(
            ["ok\tViews/Hello.axaml", "ok\tViews/Sub/World.axaml", "ok\t(control gallery)"],
            await File.ReadAllLinesAsync(Path.Combine(output, "summary.txt")));
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotAllWithABrokenFile_FailsButStillRendersTheOtherFilesAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Broken.axaml", "<TextBlock");
        _ = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        string output = Path.Combine(dir.Path, "out");

        ExitReason reason = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotAllDirectory = output });

        Assert.Equal(ExitReason.RenderFailed, reason);
        string[] summary = await File.ReadAllLinesAsync(Path.Combine(output, "summary.txt"));
        Assert.StartsWith("FAIL\tViews/Broken.axaml\t", summary[0], StringComparison.Ordinal);
        Assert.Equal("ok\tViews/Hello.axaml", summary[1]);
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotAllWithAFileThatThrowsInLayout_FailsButStillRendersTheOtherFilesAsync()
    {
        using TempDir dir = new();
        string file = dir.Write(
            "Views/Throws.axaml",
            $"""<local:FixtureThrowingControl {AvaloniaXmlns} xmlns:local="using:AxView.Tests.Fixtures" />""");
        _ = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        string output = Path.Combine(dir.Path, "out");

        ExitReason reason = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotAllDirectory = output });

        Assert.Equal(ExitReason.RenderFailed, reason);
        string[] summary = await File.ReadAllLinesAsync(Path.Combine(output, "summary.txt"));
        Assert.Contains("Layout failed.", summary[1], StringComparison.Ordinal);
        Assert.StartsWith("FAIL\tViews/Throws.axaml\t", summary[1], StringComparison.Ordinal);
        Assert.Equal("ok\tViews/Hello.axaml", summary[0]);
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotAllWithAnErrorThatOccursOnce_FailsAsync()
    {
        using TempDir dir = new();
        FixtureThrowsOnceControl.Reset();
        string file = dir.Write(
            "Views/Once.axaml", $"""<local:FixtureThrowsOnceControl {AvaloniaXmlns} xmlns:local="using:AxView.Tests.Fixtures" />""");
        string output = Path.Combine(dir.Path, "out");

        ExitReason reason = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotAllDirectory = output });

        Assert.Equal(ExitReason.RenderFailed, reason);
        string summary = await File.ReadAllTextAsync(Path.Combine(output, "summary.txt"));
        Assert.Contains("First layout failed.", summary, StringComparison.Ordinal);
    }

    // Without a first failed layout, only the subscription to the dispatcher errors finds the error.
    [AvaloniaFact]
    public async Task RunAsync_SnapshotAllWithAJobThatThrowsOnce_FailsAndNamesTheFilesAsync()
    {
        using TempDir dir = new();
        FixturePostsErrorOnceControl.Reset();
        string file = dir.Write(
            "Views/Once.axaml", $"""<local:FixturePostsErrorOnceControl {AvaloniaXmlns} xmlns:local="using:AxView.Tests.Fixtures" />""");
        _ = dir.Write("Views/Same.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        string output = Path.Combine(dir.Path, "out");

        ExitReason reason = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotAllDirectory = output });

        Assert.Equal(ExitReason.RenderFailed, reason);
        string summary = await File.ReadAllTextAsync(Path.Combine(output, "summary.txt"));
        Assert.Contains("FAIL\t(one of Views/Once.axaml, Views/Same.axaml)", summary, StringComparison.Ordinal);
        Assert.Contains(FixturePostsErrorOnceControl.Message, summary, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotAllWithAViewThatIsAlwaysBusy_EndsAsync()
    {
        using TempDir dir = new();
        string file = dir.Write(
            "Views/Busy.axaml", $"""<local:FixtureBusyControl {AvaloniaXmlns} xmlns:local="using:AxView.Tests.Fixtures" />""");

        ExitReason reason = await Runner(dir)
            .RunAsync(Options(dir, file) with { SnapshotAllDirectory = Path.Combine(dir.Path, "out") })
            .WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Equal(ExitReason.Ok, reason);
    }

    // The expected windows are the two files in the batch, the files that render again, and the gallery.
    [AvaloniaTheory]
    [InlineData(2, 5, SnapshotWindow.DefaultWidth)]
    [InlineData(int.MaxValue, 4, FixtureShrinkingControl.SmallSide)]
    public async Task RunAsync_SnapshotAllInSmallWindows_RendersAgainUntilASingleWindowHasTheSameSizeAsync(
        int smallWindows, int expectedWindows, double expectedWidth)
    {
        using TempDir dir = new();
        string xaml = $"""<local:FixtureShrinkingControl {AvaloniaXmlns} xmlns:local="using:AxView.Tests.Fixtures" />""";
        string file = dir.Write("Views/A.axaml", xaml);
        _ = dir.Write("Views/B.axaml", xaml);
        string output = Path.Combine(dir.Path, "out");
        int windows = 0;
        AppStylesCopy CreateTarget()
        {
            windows++;
            return AppStylesCopy.None;
        }

        SnapshotRunner runner = new(ProjectSet.Load(Options(dir, string.Empty)), DesignServices.None, CreateTarget, TimeSpan.Zero);
        FixtureShrinkingControl.Shrink(smallWindows);

        ExitReason reason = await runner.RunAsync(Options(dir, file) with { SnapshotAllDirectory = output });

        FixtureShrinkingControl.Shrink(0);
        using Bitmap first = new(Path.Combine(output, "Views", "A.png"));
        using Bitmap second = new(Path.Combine(output, "Views", "B.png"));
        Assert.Equal(ExitReason.Ok, reason);
        Assert.Equal(expectedWindows, windows);
        Assert.Equal([expectedWidth, expectedWidth], [first.Size.Width, second.Size.Width]);
    }

    // The gallery uses all styles and resources of the app. Its error must not stop the run before the files.
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RunAsync_SnapshotAllWithAnErrorInTheGallery_FailsButStillRendersTheFilesAsync(bool isInJob)
    {
        using TempDir dir = new();
        string file = dir.Write("Views/A.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        string output = Path.Combine(dir.Path, "out");
        bool isGallery = true;
        AppStylesCopy CreateTarget()
        {
            InvalidOperationException error = new("No gallery.");
            if (isGallery && !isInJob)
            {
                isGallery = false;
                throw error;
            }

            if (isGallery)
            {
                isGallery = false;
                Dispatcher.UIThread.Post(() => throw error);
            }

            return AppStylesCopy.None;
        }

        SnapshotRunner runner = new(ProjectSet.Load(Options(dir, string.Empty)), DesignServices.None, CreateTarget, TimeSpan.Zero);

        ExitReason reason = await runner.RunAsync(Options(dir, file) with { SnapshotAllDirectory = output });

        Assert.Equal(ExitReason.RenderFailed, reason);
        Assert.True(File.Exists(Path.Combine(output, "Views", "A.png")));
        string[] summary = await File.ReadAllLinesAsync(Path.Combine(output, "summary.txt"));
        Assert.Equal("ok\tViews/A.axaml", summary[0]);
        Assert.StartsWith("FAIL\t(control gallery)\t", summary[1], StringComparison.Ordinal);
        Assert.Contains("No gallery.", summary[1], StringComparison.Ordinal);
    }

    // A small screen makes each window smaller. The window of the gallery is without others, and tells that size.
    [AvaloniaFact]
    public async Task RunAsync_SnapshotAllOnASmallScreen_RendersEachFileOneTimeAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/A.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        _ = dir.Write("Views/B.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        int windows = 0;
        AppStylesCopy CreateTarget()
        {
            windows++;
            return AppStylesCopy.None;
        }

        SnapshotRunner runner = new(ProjectSet.Load(Options(dir, string.Empty)), DesignServices.None, CreateTarget, TimeSpan.Zero);
        using IDisposable smallScreen = Window.WindowOpenedEvent.AddClassHandler<SnapshotWindow>((window, _) => window.Height = 600);

        ExitReason reason = await runner.RunAsync(Options(dir, file) with { SnapshotAllDirectory = Path.Combine(dir.Path, "out") });

        // The gallery and the two files of the batch.
        Assert.Equal(ExitReason.Ok, reason);
        Assert.Equal(3, windows);
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotAllWithAViewThatTakesTheFocus_RendersOnlyThatViewAgainAsync()
    {
        using TempDir dir = new();
        string file = dir.Write(
            "Views/Focused.axaml", $"""<local:FixtureFocusedControl {AvaloniaXmlns} xmlns:local="using:AxView.Tests.Fixtures" />""");
        _ = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        int windows = 0;
        AppStylesCopy CreateTarget()
        {
            windows++;
            return AppStylesCopy.None;
        }

        SnapshotRunner runner = new(ProjectSet.Load(Options(dir, string.Empty)), DesignServices.None, CreateTarget, TimeSpan.Zero);

        ExitReason reason = await runner.RunAsync(Options(dir, file) with { SnapshotAllDirectory = Path.Combine(dir.Path, "out") });

        // Two files in the batch, the focused file again, and the gallery.
        Assert.Equal(ExitReason.Ok, reason);
        Assert.Equal(4, windows);
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotAllWithFilesWithoutAView_SkipsThemAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        _ = dir.Write("Controls/Badge.axaml", $"""<TextBlock {AvaloniaXmlns} Text="1" />""");
        _ = dir.Write("App.axaml", $"<Application {AvaloniaXmlns} />");
        _ = dir.Write("Theme/Colors.axaml", $"<ResourceDictionary {AvaloniaXmlns} />");
        _ = dir.Write(
            "Theme/Shown.axaml", $"<Styles {AvaloniaXmlns}><Design.PreviewWith><TextBlock /></Design.PreviewWith></Styles>");
        string output = Path.Combine(dir.Path, "out");

        ExitReason reason = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotAllDirectory = output });

        Assert.Equal(ExitReason.Ok, reason);
        Assert.Equal(
            [
                "skip\tApp.axaml\tThe app file has no view.",
                "ok\tControls/Badge.axaml",
                "skip\tTheme/Colors.axaml\tNo Design.PreviewWith control.",
                "ok\tTheme/Shown.axaml",
                "ok\tViews/Hello.axaml",
                "ok\t(control gallery)",
            ],
            await File.ReadAllLinesAsync(Path.Combine(output, "summary.txt")));
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotAll_SharesTheSettleTimeBetweenFilesAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/View0.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        for (int i = 1; i < 8; i++)
        {
            _ = dir.Write($"Views/View{i}.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        }

        TimeSpan settle = TimeSpan.FromSeconds(1);
        SnapshotRunner runner = new(ProjectSet.Load(Options(dir, string.Empty)), DesignServices.None, () => AppStylesCopy.None, settle);
        Stopwatch watch = Stopwatch.StartNew();

        ExitReason reason = await runner.RunAsync(Options(dir, file) with { SnapshotAllDirectory = Path.Combine(dir.Path, "out") });

        // One wait for the eight files and one for the gallery. Eight separate waits take at least 9 seconds.
        Assert.Equal(ExitReason.Ok, reason);
        Assert.InRange(watch.Elapsed, settle * 2, settle * 7);
    }

    [AvaloniaFact]
    public async Task RunAsync_SnapshotAll_WritesTheControlGalleryAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");
        string output = Path.Combine(dir.Path, "out");

        _ = await Runner(dir).RunAsync(Options(dir, file) with { SnapshotAllDirectory = output });

        Assert.True(File.Exists(Path.Combine(output, "axview-gallery.png")));
    }

    [AvaloniaFact]
    public async Task RunAsync_Preview_ThrowsAsync()
    {
        using TempDir dir = new();
        string file = dir.Write("Views/Hello.axaml", $"""<TextBlock {AvaloniaXmlns} Text="Hello" />""");

        _ = await Assert.ThrowsAsync<ArgumentException>(() => Runner(dir).RunAsync(Options(dir, file)));
    }

    private static async Task<JsonElement> SaveReportAsync(TempDir dir, string file, ExitReason expected, string? viewModelName = null)
    {
        string reportPath = Path.Combine(dir.Path, "out", "report.json");
        HostOptions options = Options(dir, file) with
        {
            SnapshotPath = Path.Combine(dir.Path, "shot.png"),
            ViewModelName = viewModelName,
            ReportPath = reportPath,
        };

        ExitReason reason = await Runner(dir).RunAsync(options);

        Assert.Equal(expected, reason);
        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(reportPath));
        return document.RootElement.Clone();
    }

    private static string AnimatedView(string iterations, string property, string from, string to) =>
        $"""
        <Border {AvaloniaXmlns} Background="Black">
          <Border.Styles>
            <Style Selector="Border">
              <Style.Animations>
                <Animation Duration="0:0:3" IterationCount="{iterations}">
                  <KeyFrame Cue="0%"><Setter Property="{property}" Value="{from}" /></KeyFrame>
                  <KeyFrame Cue="100%"><Setter Property="{property}" Value="{to}" /></KeyFrame>
                </Animation>
              </Style.Animations>
            </Style>
          </Border.Styles>
        </Border>
        """;

    private static SnapshotRunner Runner(TempDir dir, TimeSpan settleDelay = default) =>
        new(ProjectSet.Load(Options(dir, string.Empty)), DesignServices.None, () => AppStylesCopy.None, settleDelay);

    private static HostOptions Options(TempDir dir, string file) =>
        new(file, dir.Path, "AxView.Tests", null, "Loader.dll", null, null);
}
