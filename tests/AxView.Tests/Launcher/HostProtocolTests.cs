using AxView.Protocol;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class HostProtocolTests
{
    private static readonly HostOptions full = new(
        AxamlPath: "/src/Ui/Views/Main.axaml",
        ProjectDirectory: "/src/Ui",
        AssemblyName: "Ui",
        AppAssemblyName: "Desktop",
        LoaderPath: "/nuget/loader.dll",
        SnapshotPath: "/out/shot.png",
        HandOffFile: "/tmp/hand-off.json",
        SetupError: "The app is not built.",
        SettingsFile: "/tools/axview/settings.json",
        AppProjectDirectory: "/src/Desktop",
        ViewModelName: "Ui.ViewModels.MainViewModel",
        ReferencedProjects: string.Join(Path.PathSeparator, "/src/Core", "/src/Common"),
        ChromeThemePath: "/nuget/theme.dll",
        Size: new PreviewSize(PreviewSizePreset.Custom, 500, 300),
        Theme: PreviewTheme.Dark,
        TreePath: "/out/tree.json",
        ReportPath: "/out/report.json",
        OutputDirectory: "/src/Desktop/bin/Debug/net9.0",
        FitsContent: true,
        ChecksLayout: true,
        ComparePath: "/saved/shot.png",
        JitProfileDirectory: "/home/user/AxView/shadow/1234",
        ChannelName: "axview-0123456789ab");

    // The full options without the options that need a snapshot.
    private static readonly HostOptions fullPreview = full with { SnapshotPath = null, ViewModelName = null, TreePath = null, ReportPath = null, ComparePath = null };

    [Fact]
    public void Parse_ReadsTheArgumentsThatToArgumentsWrites()
    {
        HostOptions parsed = HostOptions.Parse(full.ToArguments());

        Assert.Equal(full, parsed);
    }

    [Fact]
    public void Parse_ReadsTheStateThatToArgumentsWrites()
    {
        HostOptions options = full with { State = new StateRequest(ElementState.PointerOver, "Save: all") };

        Assert.Equal(options, HostOptions.Parse(options.ToArguments()));
    }

    [Fact]
    public void Parse_RejectsAStateWithoutASnapshot()
    {
        HostOptions options = fullPreview with { State = new StateRequest(ElementState.Pressed, "btnSave") };

        _ = Assert.Throws<ArgumentException>(() => HostOptions.Parse(options.ToArguments()));
    }

    [Fact]
    public void Parse_ReadsTheArgumentsWithoutTheOptionalValues()
    {
        HostOptions options = full with
        {
            AppAssemblyName = null,
            SnapshotPath = null,
            HandOffFile = null,
            SetupError = null,
            SettingsFile = null,
            AppProjectDirectory = null,
            ViewModelName = null,
            ReferencedProjects = null,
            ChromeThemePath = null,
            Size = null,
            Theme = null,
            TreePath = null,
            ReportPath = null,
            OutputDirectory = null,
            FitsContent = false,
            ChecksLayout = false,
            ComparePath = null,
            ChannelName = null,
        };

        HostOptions parsed = HostOptions.Parse(options.ToArguments());

        Assert.Equal(options, parsed);
    }

    [Fact]
    public void Parse_ReadsTheSnapshotFolder()
    {
        HostOptions options = fullPreview with { SnapshotAllDirectory = "/out/shots" };

        HostOptions parsed = HostOptions.Parse(options.ToArguments());

        Assert.Equal(options, parsed);
    }

    [Fact]
    public void Parse_ReadsTheVariants()
    {
        HostOptions options = fullPreview with { SnapshotAllDirectory = "/out/shots", Size = null, Theme = null, Variants = "Phone-Dark,Tablet-Dark" };

        HostOptions parsed = HostOptions.Parse(options.ToArguments());

        Assert.Equal(options, parsed);
        Assert.Equal(["Phone-Dark", "Tablet-Dark"], parsed.SnapshotVariants.Select(variant => variant.Name));
    }

    [Fact]
    public void Parse_ReadsTheCultureInAnyCase()
    {
        string[] args = [.. full.ToArguments(), "--culture", "CS-cz"];

        HostOptions parsed = HostOptions.Parse(args);

        Assert.Equal(full with { Culture = "cs-CZ" }, parsed);
        Assert.Equal(parsed, HostOptions.Parse(parsed.ToArguments()));
    }

    [Theory]
    [InlineData("Phone,Tablet", "Dark", "cs-CZ,ar", "Phone-Dark-cs-CZ,Phone-Dark-ar,Tablet-Dark-cs-CZ,Tablet-Dark-ar")]
    [InlineData(null, null, "en,cs", "en,cs")]
    [InlineData("500x300", null, "sr-Latn,cs", "500x300-sr-Latn,500x300-cs")]
    [InlineData(null, "Light,Dark", null, "Light,Dark")]
    public void Combine_GivesVariantsThatParseReads(string? sizes, string? themes, string? cultures, string names)
    {
        IReadOnlyList<SnapshotVariant> variants = SnapshotVariant.Combine(sizes, themes, cultures);

        Assert.Equal(names, string.Join(',', variants.Select(variant => variant.Name)));
        Assert.Equal(variants, SnapshotVariant.Parse(SnapshotVariant.ToArgument(variants)));
    }

    [Fact]
    public void Parse_RejectsAVariantThatIsNotASize()
    {
        string[] args = [.. (fullPreview with { SnapshotAllDirectory = "/out/shots" }).ToArguments(), "--variants", "Phone,Huge"];

        _ = Assert.Throws<ArgumentException>(() => HostOptions.Parse(args));
    }

    [Fact]
    public void For_GivesEachFileTheNameOfTheVariant()
    {
        HostOptions options = fullPreview with
        {
            SnapshotPath = Path.Combine("out", "main.png"),
            TreePath = "tree.json",
            ReportPath = "report.json",
            Variants = "Phone-Dark,500x300-Light",
        };

        HostOptions variant = options.For(options.SnapshotVariants[1]);

        Assert.Null(variant.Variants);
        Assert.Equal(PreviewSize.Parse("500x300"), variant.Size);
        Assert.Equal(PreviewTheme.Light, variant.Theme);
        Assert.Equal(Path.Combine("out", "main.500x300-Light.png"), variant.SnapshotPath);
        Assert.Equal("tree.500x300-Light.json", variant.TreePath);
        Assert.Equal("report.500x300-Light.json", variant.ReportPath);
    }

    [Fact]
    public void For_ComparesEachVariantWithItsOwnSavedPictures()
    {
        HostOptions one = fullPreview with { SnapshotPath = "main.png", ComparePath = Path.Combine("saved", "main.png"), Variants = "Phone,Tablet" };
        HostOptions all = fullPreview with { SnapshotAllDirectory = "shots", ComparePath = "saved", Variants = "Phone,Tablet" };

        Assert.Equal(Path.Combine("saved", "main.Phone.png"), one.For(one.SnapshotVariants[0]).ComparePath);
        Assert.Equal(Path.Combine("saved", "Tablet"), all.For(all.SnapshotVariants[1]).ComparePath);
    }

    // For example, /home is a link to /var/home on some systems.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Parse_RejectsAComparisonWithALinkToTheOutput(bool isFileLink)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows keeps the links.");
        using TempDir dir = new();
        string shots = Path.GetDirectoryName(dir.Write("shots/main.png"))!;
        string link = Path.Combine(dir.Path, isFileLink ? "saved.png" : "link");
        string output = Path.Combine(shots, "main.png");
        _ = isFileLink ? File.CreateSymbolicLink(link, output) : Directory.CreateSymbolicLink(link, shots);
        HostOptions options = fullPreview with { SnapshotPath = output, ComparePath = isFileLink ? link : Path.Combine(link, "main.png") };

        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.Parse(options.ToArguments()));

        Assert.Contains("--compare", ex.Message, StringComparison.Ordinal);
    }

    // The system reads the relative target from the real folder of the link, not from the path that the user typed.
    [Fact]
    public void Parse_RejectsAComparisonWithARelativeLinkInALinkedFolder()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows keeps the links.");
        using TempDir dir = new();
        string output = dir.Write("disk/shots/main.png");
        string saved = Directory.CreateDirectory(Path.Combine(dir.Path, "disk", "saved")).FullName;
        _ = File.CreateSymbolicLink(Path.Combine(saved, "main.png"), Path.Combine("..", "shots", "main.png"));
        string link = Directory.CreateSymbolicLink(Path.Combine(dir.Path, "link"), saved).FullName;
        HostOptions options = fullPreview with { SnapshotPath = output, ComparePath = Path.Combine(link, "main.png") };

        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.Parse(options.ToArguments()));

        Assert.Contains("--compare", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_RejectsAComparisonWithALinkToALink_ThatEndsWithASeparator()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows keeps the links.");
        using TempDir dir = new();
        string output = Path.Combine(dir.Path, "disk", "main.png");
        _ = Directory.CreateDirectory(Path.Combine(dir.Path, "disk", "sub"));
        _ = File.CreateSymbolicLink(Path.Combine(dir.Path, "disk", "sub", "second"), Path.Combine("..", "main.png"));
        string first = Path.Combine(dir.Path, "first");
        _ = File.CreateSymbolicLink(first, Path.Combine("disk", "sub", "second") + Path.DirectorySeparatorChar);
        HostOptions options = fullPreview with { SnapshotPath = output, ComparePath = first };

        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.Parse(options.ToArguments()));

        Assert.Contains("--compare", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_RejectsAComparisonWithALinkToItself()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows keeps the links.");
        using TempDir dir = new();
        string link = Path.Combine(dir.Path, "a.png");
        _ = File.CreateSymbolicLink(link, Path.Combine(dir.Path, "b.png"));
        _ = File.CreateSymbolicLink(Path.Combine(dir.Path, "b.png"), link);
        HostOptions options = fullPreview with { SnapshotPath = Path.Combine(dir.Path, "main.png"), ComparePath = link };

        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.Parse(options.ToArguments()));

        Assert.Contains(link, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_ReadsThatTheWindowShowsInactive()
    {
        HostOptions options = fullPreview with { Size = null, Theme = null, FitsContent = false, ChecksLayout = false };

        Assert.True(HostOptions.Parse((options with { ShowsInactive = true }).ToArguments()).ShowsInactive);
        Assert.False(HostOptions.Parse(options.ToArguments()).ShowsInactive);
    }

    // The run would write over the saved pictures, and find no difference.
    [Theory]
    [InlineData("shots", "shots")]
    [InlineData("shots", "shots/")]
    [InlineData("shots", "other/../shots")]
    public void Parse_RejectsAComparisonWithTheOutput(string output, string saved)
    {
        HostOptions options = fullPreview with { SnapshotAllDirectory = output, ComparePath = saved };

        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.Parse(options.ToArguments()));

        Assert.Contains("--compare", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Mode_GivesTheHostModeOfTheOptions()
    {
        Assert.Equal(HostMode.Snapshot, full.Mode);
        Assert.Equal(HostMode.Preview, fullPreview.Mode);
        Assert.Equal(HostMode.SnapshotAll, (fullPreview with { SnapshotAllDirectory = "/out" }).Mode);
    }

    [Fact]
    public void Parse_RejectsASnapshotWithASnapshotFolder()
    {
        string[] args = [.. full.ToArguments(), "--snapshot-all", "/out/shots"];

        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.Parse(args));

        Assert.Contains("--snapshot-all", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_RejectsAViewModelWithoutASnapshot()
    {
        string[] args = [.. (fullPreview with { ViewModelName = full.ViewModelName }).ToArguments()];

        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.Parse(args));

        Assert.Contains("--view-model", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_RejectsAViewModelWithASnapshotFolder()
    {
        string[] args = [.. (fullPreview with { ViewModelName = full.ViewModelName, SnapshotAllDirectory = "/out/shots" }).ToArguments()];

        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.Parse(args));

        Assert.Contains("--view-model", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_ReadsTheRenderFlagsWithASnapshotFolder()
    {
        HostOptions options = fullPreview with { SnapshotAllDirectory = "/out/shots" };

        HostOptions parsed = HostOptions.Parse(options.ToArguments());

        Assert.Equal(options, parsed);
    }

    [Fact]
    public void Parse_RejectsATreeWithoutASnapshot()
    {
        string[] args = [.. (fullPreview with { TreePath = full.TreePath }).ToArguments()];

        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.Parse(args));

        Assert.Contains("--tree", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_RejectsAReportWithoutASnapshot()
    {
        string[] args = [.. (fullPreview with { ReportPath = full.ReportPath }).ToArguments()];

        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.Parse(args));

        Assert.Contains("--report", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_RejectsATreeWithASnapshotFolder()
    {
        HostOptions options = fullPreview with { TreePath = full.TreePath, SnapshotAllDirectory = "/out/shots" };

        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.Parse(options.ToArguments()));

        Assert.Contains("--tree", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--size", "Phone")]
    [InlineData("--theme", "Dark")]
    [InlineData("--fit-content", "true")]
    [InlineData("--compare", "/saved")]
    public void ValidateMode_RejectsARenderFlagWithoutASnapshot(string key, string value)
    {
        HostOptions preview = fullPreview with { Size = null, Theme = null, FitsContent = false, ChecksLayout = false };
        string[] args = [.. preview.ToArguments(), key, value];

        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.Parse(args));

        Assert.Contains(key, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_RejectsAFitContentValueThatIsNotABoolean()
    {
        string[] args = [.. (full with { FitsContent = false }).ToArguments(), "--fit-content", "maybe"];

        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.Parse(args));

        Assert.Contains("--fit-content", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_RejectsASizeThatIsNotASize()
    {
        string[] args = [.. (full with { Size = null }).ToArguments(), "--size", "Huge"];

        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.Parse(args));

        Assert.Contains("'Huge'", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Default", (int)PreviewTheme.Default)]
    [InlineData("light", (int)PreviewTheme.Light)]
    [InlineData("DARK", (int)PreviewTheme.Dark)]
    public void ParseTheme_ReadsTheNameInAnyCase(string text, int theme) =>
        Assert.Equal((PreviewTheme)theme, HostOptions.ParseTheme(text));

    [Theory]
    [InlineData("Blue")]
    [InlineData("1")]
    [InlineData("")]
    public void ParseTheme_RejectsAnUnknownName(string text)
    {
        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.ParseTheme(text));

        Assert.Contains($"'{text}'", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ReferencedProjectDirectories_SplitsTheOption()
    {
        Assert.Equal(["/src/Core", "/src/Common"], full.ReferencedProjectDirectories);
        Assert.Empty((full with { ReferencedProjects = null }).ReferencedProjectDirectories);
    }

    [Fact]
    public void Parse_RejectsAnUnknownKey()
    {
        string[] args = [.. full.ToArguments(), "--color", "Red"];

        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.Parse(args));

        Assert.Contains("--color", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_RejectsAKeyWithoutAValue()
    {
        string[] args = [.. full.ToArguments(), "--snapshot"];

        _ = Assert.Throws<ArgumentException>(() => HostOptions.Parse(args));
    }

    [Fact]
    public void Parse_RejectsADuplicateKey()
    {
        string[] args = [.. full.ToArguments(), "--assembly", "Other"];

        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.Parse(args));

        Assert.Contains("--assembly", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_RejectsAMissingRequiredKey()
    {
        string[] args = [.. full.ToArguments().Where((_, index) => index > 1)];

        ArgumentException ex = Assert.Throws<ArgumentException>(() => HostOptions.Parse(args));

        Assert.Contains("--axaml", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ExitReason_KeepsTheExitCodesThatScriptsSee()
    {
        Assert.Equal(
            [0, 1, 2, 3, 4],
            [
                (int)ExitReason.Ok,
                (int)ExitReason.RenderFailed,
                (int)ExitReason.BadArguments,
                (int)ExitReason.SwitchProject,
                (int)ExitReason.SetupFailed,
            ]);
    }

    [Theory]
    [InlineData((int)ExitReason.SwitchProject)]
    [InlineData((int)ExitReason.Rebuild)]
    public void Take_GivesTheHandOffThatSaveWrites(int reasonCode)
    {
        using TempDir dir = new();
        string file = Path.Combine(dir.Path, "hand-off.json");
        HandOff handOff = new((ExitReason)reasonCode, "/src/Other/Views/Main.axaml");

        int exitCode = handOff.Save(file);

        Assert.Equal(reasonCode, exitCode);
        Assert.Equal(handOff, HandOff.Take(file, exitCode));
    }

    [Fact]
    public void Take_DeletesTheFile()
    {
        using TempDir dir = new();
        string file = Path.Combine(dir.Path, "hand-off.json");
        int exitCode = new HandOff(ExitReason.Rebuild, "/src/Ui/Views/Main.axaml").Save(file);

        _ = HandOff.Take(file, exitCode);

        Assert.False(File.Exists(file));
    }

    [Fact]
    public void Take_ReturnsNullWhenTheHostWroteNoHandOff()
    {
        using TempDir dir = new();

        Assert.Null(HandOff.Take(Path.Combine(dir.Path, "hand-off.json"), (int)ExitReason.SwitchProject));
    }

    [Theory]
    [InlineData((int)ExitReason.Ok)]
    [InlineData((int)ExitReason.RenderFailed)]
    public void Take_IgnoresTheFileForAnExitCodeWithoutAHandOff(int exitCode)
    {
        using TempDir dir = new();
        string file = Path.Combine(dir.Path, "hand-off.json");
        _ = new HandOff(ExitReason.SwitchProject, "/src/Other/Views/Main.axaml").Save(file);

        Assert.Null(HandOff.Take(file, exitCode));
    }

    [Fact]
    public void Constructor_RejectsAReasonWithoutAHandOff() =>
        Assert.Throws<ArgumentException>(() => new HandOff(ExitReason.Ok, "/src/Ui/Views/Main.axaml"));
}
