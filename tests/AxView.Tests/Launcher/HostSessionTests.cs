using AxView.Building;
using AxView.Hosting;
using AxView.Protocol;
using AxView.Resolution;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class HostSessionTests
{
    private const string SettingsFile = "/tools/axview/settings.json";

    [Fact]
    public async Task RunAsync_ReturnsTheExitCodeOfTheHostAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.RenderFailed);
        List<string> opened = [];

        int exitCode = await Session(hosts).RunAsync(view, outputDir: null, opened.Add, new SnapshotRequest(Path: "shot.png"));

        Assert.Equal((int)ExitReason.RenderFailed, exitCode);
        Assert.Equal([view], opened);
        HostOptions options = Assert.Single(hosts.Runs);
        Assert.Equal(view, options.AxamlPath);
        Assert.Equal("shot.png", options.SnapshotPath);
        Assert.Null(options.SettingsFile);
        Assert.Equal(Path.Combine(dir.Path, "src", "Ui", "bin", "Debug", "net9.0"), options.OutputDirectory);
    }

    [Fact]
    public async Task RunAsync_GivesTheSnapshotFolderToTheHostAndIgnoresTheSettingsAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Ok);

        _ = await Session(hosts).RunAsync(view, null, _ => { }, new SnapshotRequest(AllDirectory: "/out/shots"));

        HostOptions options = Assert.Single(hosts.Runs);
        Assert.Equal("/out/shots", options.SnapshotAllDirectory);
        Assert.Null(options.SettingsFile);
    }

    [Fact]
    public async Task RunAsync_GivesTheViewModelNameToTheHostAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Ok);

        _ = await Session(hosts).RunAsync(view, null, _ => { }, new SnapshotRequest("shot.png", ViewModelName: "Ui.MainViewModel"));

        Assert.Equal("Ui.MainViewModel", Assert.Single(hosts.Runs).ViewModelName);
    }

    [Fact]
    public async Task RunAsync_GivesTheRenderFlagsToTheHostAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Ok);
        PreviewSize size = new(PreviewSizePreset.Custom, 500, 300);

        _ = await Session(hosts).RunAsync(view, null, _ => { }, new SnapshotRequest("shot.png", Size: size, Theme: PreviewTheme.Dark, TreePath: "tree.json", ReportPath: "report.json", FitsContent: true, ChecksLayout: true, ComparePath: "saved.png"));

        HostOptions options = Assert.Single(hosts.Runs);
        Assert.Equal(size, options.Size);
        Assert.Equal(PreviewTheme.Dark, options.Theme);
        Assert.Equal("tree.json", options.TreePath);
        Assert.Equal("report.json", options.ReportPath);
        Assert.True(options.FitsContent);
        Assert.True(options.ChecksLayout);
        Assert.Equal("saved.png", options.ComparePath);
    }

    [Fact]
    public async Task RunAsync_GivesTheVariantsToTheHostAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Ok);

        _ = await Session(hosts).RunAsync(view, null, _ => { }, new SnapshotRequest("shot.png", Variants: "Phone,Tablet"));

        Assert.Equal("Phone,Tablet", Assert.Single(hosts.Runs).Variants);
    }

    [Fact]
    public async Task RunAsync_GivesTheCultureToTheHostAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Ok);

        _ = await Session(hosts).RunAsync(view, null, _ => { }, new SnapshotRequest("shot.png", Culture: "cs-CZ"));

        Assert.Equal("cs-CZ", Assert.Single(hosts.Runs).Culture);
    }

    [Fact]
    public async Task RunAsync_StartsANewHostForTheFileOfTheHandOffAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string first = AppFixture.WriteProject(dir, "First");
        string second = AppFixture.WriteProject(dir, "Second");
        string firstOutput = Path.Combine(dir.Path, "src", "First", "bin", "Debug", "net9.0");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.SwitchProject, nextFile: second);
        hosts.Enqueue(ExitReason.Ok);
        List<string> opened = [];

        int exitCode = await Session(hosts).RunAsync(first, firstOutput, opened.Add);

        Assert.Equal((int)ExitReason.Ok, exitCode);
        Assert.Equal([first, second], opened);
        Assert.Equal([first, second], hosts.Runs.Select(options => options.AxamlPath));
        Assert.Equal("Second", hosts.Runs[1].AssemblyName);
        Assert.False(File.Exists(hosts.Runs[0].HandOffFile));
        Assert.All(hosts.Runs, options => Assert.Equal(SettingsFile, options.SettingsFile));
    }

    [Fact]
    public async Task RunAsync_StartsTheHostAgainOnThePreviousFileWhenTheNextFileFailsAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string first = AppFixture.WriteProject(dir, "First");
        _ = dir.Write("src/Unbuilt/Unbuilt.csproj", "<Project />");
        string unbuilt = dir.Write("src/Unbuilt/Views/Main.axaml");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.SwitchProject, nextFile: unbuilt);
        hosts.Enqueue(ExitReason.Ok);
        List<string> opened = [];

        int exitCode = await Session(hosts).RunAsync(first, outputDir: null, opened.Add);

        Assert.Equal((int)ExitReason.Ok, exitCode);
        Assert.Equal([first], opened);
        Assert.Equal([first, first], hosts.Runs.Select(options => options.AxamlPath));
        Assert.Null(hosts.Runs[0].SetupError);
        Assert.StartsWith("Cannot open the file:", hosts.Runs[1].SetupError, StringComparison.Ordinal);
        Assert.Contains("Unbuilt", hosts.Runs[1].SetupError, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RunAsync_FailedSwitchThenRebuild_KeepsTheGivenOutputAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string first = AppFixture.WriteProject(dir, "First");
        string givenOutput = AppFixture.WriteAppOutput(dir, "src/First/bin/Release/net9.0", "First", "First");
        _ = dir.Write("src/Unbuilt/Unbuilt.csproj", "<Project />");
        string unbuilt = dir.Write("src/Unbuilt/Views/Main.axaml");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.SwitchProject, nextFile: unbuilt);
        hosts.Enqueue(ExitReason.Rebuild, nextFile: first);
        hosts.Enqueue(ExitReason.Ok);

        _ = await Session(hosts).RunAsync(first, givenOutput, _ => { });

        Assert.Equal([givenOutput, givenOutput, givenOutput], hosts.Runs.Select(options => options.OutputDirectory));
    }

    [Fact]
    public async Task RunAsync_StopsWhenTheHostAsksForASwitchWithoutAHandOffAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.SwitchProject);

        int exitCode = await Session(hosts).RunAsync(view, outputDir: null, _ => { });

        Assert.Equal((int)ExitReason.SwitchProject, exitCode);
        _ = Assert.Single(hosts.Runs);
    }

    [Fact]
    public async Task RunAsync_BuildsTheAppAndStartsTheHostAgainOnTheFileOfTheHandOffAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        string other = dir.Write("src/Ui/Views/Other.axaml");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Rebuild, nextFile: other);
        hosts.Enqueue(ExitReason.Ok);
        FakeOutputBuilder builder = new();

        int exitCode = await Session(hosts, builder).RunAsync(view, outputDir: null, _ => { });

        Assert.Equal((int)ExitReason.Ok, exitCode);
        AppOutput built = Assert.Single(builder.Builds);
        Assert.Equal(Path.Combine(dir.Path, "src", "Ui", "bin", "Debug", "net9.0"), built.Directory);
        Assert.Equal([view, other], hosts.Runs.Select(options => options.AxamlPath));
        Assert.Null(hosts.Runs[1].SetupError);
        Assert.Equal(SettingsFile, hosts.Runs[1].SettingsFile);
    }

    // A file that each build writes must not make an endless loop.
    [Fact]
    public async Task RunAsync_WhenTheCodeChangesDuringTheBuild_BuildsOneMoreTimeAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Rebuild, nextFile: view);
        hosts.Enqueue(ExitReason.Ok);
        FakeOutputBuilder builder = new(built: _ => dir.Write("src/Ui/MainViewModel.cs", Guid.NewGuid().ToString()));

        _ = await Session(hosts, builder).RunAsync(view, outputDir: null, _ => { });

        Assert.Equal(2, builder.Builds.Count);
        Assert.Equal(2, hosts.Runs.Count);
    }

    // The deleted file is older than the other files. The time of the newest file stays.
    [Fact]
    public async Task RunAsync_WhenTheUserDeletesAnOldFileDuringTheBuild_BuildsOneMoreTimeAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        string old = dir.Write("src/Ui/Old.cs", "// old");
        File.SetLastWriteTimeUtc(old, new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        File.SetLastWriteTimeUtc(dir.Write("src/Ui/New.cs", "// new"), new DateTime(2021, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Rebuild, nextFile: view);
        hosts.Enqueue(ExitReason.Ok);
        FakeOutputBuilder builder = new(built: _ => File.Delete(old));

        _ = await Session(hosts, builder).RunAsync(view, outputDir: null, _ => { });

        Assert.Equal(2, builder.Builds.Count);
    }

    [Fact]
    public async Task RunAsync_ShowsTheProgressOfTheBuildUntilTheBuildStopsAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Rebuild, nextFile: view);
        hosts.Enqueue(ExitReason.Ok);
        FakeOutputBuilder builder = new();
        FakeBuildDisplay display = new();

        _ = await Session(hosts, builder, display).RunAsync(view, outputDir: null, _ => { });

        FakeBuildProgress progress = Assert.Single(display.Shown);
        Assert.Equal("Ui", progress.AppName);
        Assert.Equal([FakeOutputBuilder.BuildLine], progress.Lines);
        Assert.Equal(progress.Cancellation, Assert.Single(builder.Cancellations));
        Assert.True(progress.IsDisposed);
    }

    [Fact]
    public async Task RunAsync_ClosesTheBuildProgressWhenTheBuildFailsAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Rebuild, nextFile: view);
        hosts.Enqueue(ExitReason.Ok);
        FakeBuildDisplay display = new();

        _ = await Session(hosts, new FakeOutputBuilder("error"), display).RunAsync(view, null, _ => { });

        Assert.True(Assert.Single(display.Shown).IsDisposed);
    }

    [Fact]
    public async Task RunAsync_ShowsTheBuildErrorInTheNextHostWhenTheBuildFailsAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        string other = dir.Write("src/Ui/Views/Other.axaml");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Rebuild, nextFile: other);
        hosts.Enqueue(ExitReason.Ok);
        FakeOutputBuilder builder = new("Program.cs(3,1): error CS1002: ; expected");

        _ = await Session(hosts, builder).RunAsync(view, outputDir: null, _ => { });

        Assert.Equal([view, other], hosts.Runs.Select(options => options.AxamlPath));
        Assert.Equal("Program.cs(3,1): error CS1002: ; expected", hosts.Runs[1].SetupError);
    }

    [Fact]
    public async Task RunAsync_BuildsTheAppBeforeTheFirstHostWhenACodeFileIsNewerThanTheOutputAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        File.SetLastWriteTimeUtc(dir.Write("src/Ui/MainViewModel.cs"), DateTime.UtcNow.AddHours(1));
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Ok);
        FakeOutputBuilder builder = new();

        _ = await Session(hosts, builder).RunAsync(view, outputDir: null, _ => { });

        AppOutput built = Assert.Single(builder.Builds);
        Assert.Equal(Path.Combine(dir.Path, "src", "Ui", "bin", "Debug", "net9.0"), built.Directory);
        Assert.Null(Assert.Single(hosts.Runs).SetupError);
    }

    [Fact]
    public async Task RunAsync_BuildsTheAppWhenACodeFileOfAReferencedProjectIsNewerThanTheOutputAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        _ = dir.Write("src/Ui/Ui.csproj", """<Project><ItemGroup><ProjectReference Include="../Core/Core.csproj" /></ItemGroup></Project>""");
        _ = dir.Write("src/Core/Core.csproj", "<Project />");
        File.SetLastWriteTimeUtc(dir.Write("src/Core/Service.cs"), DateTime.UtcNow.AddHours(1));
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Ok);
        FakeOutputBuilder builder = new();

        _ = await Session(hosts, builder).RunAsync(view, outputDir: null, _ => { });

        _ = Assert.Single(builder.Builds);
    }

    [Fact]
    public async Task RunAsync_StartsTheFirstHostWithoutABuildWhenTheOutputIsNewerThanTheCodeAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        File.SetLastWriteTimeUtc(dir.Write("src/Ui/MainViewModel.cs"), DateTime.UtcNow.AddHours(-1));
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Ok);
        FakeOutputBuilder builder = new();

        _ = await Session(hosts, builder).RunAsync(view, outputDir: null, _ => { });

        Assert.Empty(builder.Builds);
        _ = Assert.Single(hosts.Runs);
    }

    [Fact]
    public async Task RunAsync_BuildsTheAppWhenATranslationIsNewerThanTheOutputAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        File.SetLastWriteTimeUtc(dir.Write("src/Ui/Texts.cs.resx"), DateTime.UtcNow.AddHours(1));
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Ok);
        FakeOutputBuilder builder = new();

        _ = await Session(hosts, builder).RunAsync(view, outputDir: null, _ => { });

        _ = Assert.Single(builder.Builds);
    }

    // The build after a change of a translation writes only the resource assembly of the culture.
    [Fact]
    public async Task RunAsync_StartsTheFirstHostWithoutABuildWhenTheResourceAssemblyIsNewerThanTheCodeAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        File.SetLastWriteTimeUtc(dir.Write("src/Ui/MainViewModel.cs"), DateTime.UtcNow.AddHours(1));
        File.SetLastWriteTimeUtc(dir.Write("src/Ui/bin/Debug/net9.0/cs/Ui.resources.dll"), DateTime.UtcNow.AddHours(2));
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Ok);
        FakeOutputBuilder builder = new();

        _ = await Session(hosts, builder).RunAsync(view, outputDir: null, _ => { });

        Assert.Empty(builder.Builds);
    }

    // The output of another runtime is in a folder of this output. Its build does not write this output.
    [Fact]
    public async Task RunAsync_BuildsTheAppWhenOnlyAResourceAssemblyOfANestedOutputIsNewerThanTheCodeAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        File.SetLastWriteTimeUtc(dir.Write("src/Ui/Texts.cs.resx"), DateTime.UtcNow.AddHours(1));
        File.SetLastWriteTimeUtc(dir.Write("src/Ui/bin/Debug/net9.0/linux-x64/cs/Ui.resources.dll"), DateTime.UtcNow.AddHours(2));
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Ok);
        FakeOutputBuilder builder = new();

        _ = await Session(hosts, builder).RunAsync(view, outputDir: null, _ => { });

        _ = Assert.Single(builder.Builds);
    }

    [Fact]
    public async Task RunAsync_StartsTheFirstHostWithoutABuildWhenTheOutputIsGivenAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        File.SetLastWriteTimeUtc(dir.Write("src/Ui/MainViewModel.cs"), DateTime.UtcNow.AddHours(1));
        string output = Path.Combine(dir.Path, "src", "Ui", "bin", "Debug", "net9.0");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Ok);
        FakeOutputBuilder builder = new();

        _ = await Session(hosts, builder).RunAsync(view, output, _ => { });

        Assert.Empty(builder.Builds);
    }

    [Fact]
    public async Task RunAsync_ShowsTheBuildErrorInTheFirstHostWhenTheFirstBuildFailsAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        File.SetLastWriteTimeUtc(dir.Write("src/Ui/MainViewModel.cs"), DateTime.UtcNow.AddHours(1));
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Ok);
        FakeBuildDisplay display = new();

        _ = await Session(hosts, new FakeOutputBuilder("MainViewModel.cs(3,1): error CS1002: ; expected"), display)
            .RunAsync(view, outputDir: null, _ => { });

        HostOptions options = Assert.Single(hosts.Runs);
        Assert.Equal(view, options.AxamlPath);
        Assert.Equal("MainViewModel.cs(3,1): error CS1002: ; expected", options.SetupError);
        Assert.True(Assert.Single(display.Shown).IsDisposed);
    }

    // The preview shows the build error in its window. A snapshot of the old code would look like a good result.
    [Theory]
    [InlineData("shot.png", null)]
    [InlineData(null, "shots")]
    public async Task RunAsync_SnapshotWhenTheFirstBuildFails_ThrowsTheBuildErrorAsync(string? path, string? allDirectory)
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        File.SetLastWriteTimeUtc(dir.Write("src/Ui/MainViewModel.cs"), DateTime.UtcNow.AddHours(1));
        FakeHostProcess hosts = new();

        PreviewSetupException error = await Assert.ThrowsAsync<PreviewSetupException>(
            () => Session(hosts, new FakeOutputBuilder("The build failed."))
                .RunAsync(view, outputDir: null, _ => { }, new SnapshotRequest(path, allDirectory)));

        Assert.Equal("The build failed.", error.Message);
        Assert.Empty(hosts.Runs);
    }

    [Fact]
    public async Task RunAsync_StartsNoHostWhenTheSetupFailsAsync()
    {
        using TempDir dir = new();
        FakeHostProcess hosts = new();

        _ = await Assert.ThrowsAsync<PreviewSetupException>(
            () => Session(hosts).RunAsync(Path.Combine(dir.Path, "Missing.axaml"), null, _ => { }));

        Assert.Empty(hosts.Runs);
    }

    [Fact]
    public async Task RunAsync_LibraryWithoutADesktopApp_BuildsAShellAppAndRunsTheHostInItAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("repo/Repo.sln");
        _ = dir.Write("repo/src/Ui/Ui.csproj", "<Project />");
        string view = dir.Write("repo/src/Ui/Views/Main.axaml");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Ok);
        hosts.Enqueue(ExitReason.Ok);
        FakeOutputBuilder builder = new(built: output =>
            _ = AppFixture.WriteAppOutput(dir, Path.GetRelativePath(dir.Path, output.Directory), output.AppName, "Ui"));
        HostSession session = Session(
            hosts, builder, new FakeBuildDisplay(), new ShellApps(Path.Combine(dir.Path, "shell"), new FakeProjectFactsReader(), TextWriter.Null));

        int first = await session.RunAsync(view, null, _ => { }, new SnapshotRequest("shot.png"));
        int second = await session.RunAsync(view, null, _ => { }, new SnapshotRequest("shot.png"));

        Assert.Equal([0, 0], [first, second]);
        Assert.Equal(ShellApps.AppName, Assert.Single(builder.Builds).AppName);
        Assert.All(hosts.Runs, options => Assert.Equal("Ui", options.AssemblyName));
        Assert.All(hosts.Runs, options => Assert.Equal(ShellApps.AppName, options.AppAssemblyName));
    }

    // The second build is the rebuild. A change during it needs one build more, also when the output is newer than the code.
    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 3)]
    public async Task RunAsync_WhenTheCodeChangesDuringTheRebuildOfAShellApp_BuildsOneMoreTimeAsync(bool isChanged, int builds)
    {
        using TempDir dir = new();
        _ = dir.Write("repo/Repo.sln");
        _ = dir.Write("repo/src/Ui/Ui.csproj", "<Project />");
        string old = dir.Write("repo/src/Ui/Old.cs", "// old");
        string view = dir.Write("repo/src/Ui/Views/Main.axaml");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Rebuild, view);
        hosts.Enqueue(ExitReason.Ok);
        int count = 0;
        FakeOutputBuilder builder = new(built: output =>
        {
            count++;
            if (isChanged && count == 2)
            {
                File.Delete(old);
            }

            _ = AppFixture.WriteAppOutput(dir, Path.GetRelativePath(dir.Path, output.Directory), output.AppName, "Ui");
        });
        HostSession session = Session(
            hosts, builder, new FakeBuildDisplay(), new ShellApps(Path.Combine(dir.Path, "shell"), new FakeProjectFactsReader(), TextWriter.Null));

        _ = await session.RunAsync(view, null, _ => { });

        Assert.Equal(builds, builder.Builds.Count);
    }

    // The first host starts after the build, and so does the host after a switch to another project.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RunAsync_WhenTheCodeChangesDuringTheFirstBuildOfAShellApp_BuildsOneMoreTimeAsync(bool isSwitch)
    {
        using TempDir dir = new();
        _ = dir.Write("repo/Repo.sln");
        _ = dir.Write("repo/src/Core/Core.csproj", "<Project />");
        string old = dir.Write("repo/src/Core/Old.cs", "// old");
        _ = dir.Write("repo/src/Ui/Ui.csproj", """<Project><ItemGroup><ProjectReference Include="../Core/Core.csproj" /></ItemGroup></Project>""");
        string view = dir.Write("repo/src/Ui/Views/Main.axaml");
        FakeHostProcess hosts = new();
        string first = view;
        if (isSwitch)
        {
            _ = dir.Write("Other.sln");
            first = AppFixture.WriteProject(dir, "Other");
            hosts.Enqueue(ExitReason.SwitchProject, view);
        }

        hosts.Enqueue(ExitReason.Ok);
        FakeOutputBuilder builder = new(built: output =>
        {
            File.Delete(old);
            _ = AppFixture.WriteAppOutput(dir, Path.GetRelativePath(dir.Path, output.Directory), output.AppName, "Ui");
        });
        HostSession session = Session(
            hosts, builder, new FakeBuildDisplay(), new ShellApps(Path.Combine(dir.Path, "shell"), new FakeProjectFactsReader(), TextWriter.Null));

        _ = await session.RunAsync(first, null, _ => { });

        Assert.Equal([ShellApps.AppName, ShellApps.AppName], builder.Builds.Select(build => build.AppName));
    }

    // A change of the project makes the shell app again. The new files of the shell app are not a change of the user.
    [Fact]
    public async Task RunAsync_WhenTheRebuildMakesTheShellAppAgain_BuildsOneTimeAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("repo/Repo.sln");
        string library = dir.Write("repo/src/Ui/Ui.csproj", "<Project />");
        string view = dir.Write("repo/src/Ui/Views/Main.axaml");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Rebuild, view);
        hosts.Enqueue(ExitReason.Ok);
        FakeOutputBuilder builder = new(built: output =>
        {
            _ = AppFixture.WriteAppOutput(dir, Path.GetRelativePath(dir.Path, output.Directory), output.AppName, "Ui");
            File.SetLastWriteTimeUtc(library, DateTime.UtcNow.AddHours(1));
        });
        HostSession session = Session(
            hosts, builder, new FakeBuildDisplay(), new ShellApps(Path.Combine(dir.Path, "shell"), new FakeProjectFactsReader(), TextWriter.Null));

        _ = await session.RunAsync(view, null, _ => { });

        Assert.Equal(2, builder.Builds.Count);
    }

    [Fact]
    public async Task RunAsync_RebuildOfAShellAppFails_StartsAgainOnTheOldOutputWithTheErrorAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("repo/Repo.sln");
        string library = dir.Write("repo/src/Ui/Ui.csproj", "<Project />");
        string view = dir.Write("repo/src/Ui/Views/Main.axaml");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Rebuild, view);
        hosts.Enqueue(ExitReason.Ok);
        FakeOutputBuilder builder = new(built: output =>
        {
            if (File.Exists(Path.Combine(output.Directory, "Ui.dll")))
            {
                throw new PreviewSetupException("The build failed.");
            }

            _ = AppFixture.WriteAppOutput(dir, Path.GetRelativePath(dir.Path, output.Directory), output.AppName, "Ui");

            // The project changes during the session. Thus the next build makes the shell app again.
            File.SetLastWriteTimeUtc(library, DateTime.UtcNow.AddHours(1));
        });
        HostSession session = Session(
            hosts, builder, new FakeBuildDisplay(), new ShellApps(Path.Combine(dir.Path, "shell"), new FakeProjectFactsReader(), TextWriter.Null));

        int exitCode = await session.RunAsync(view, null, _ => { });

        Assert.Equal(0, exitCode);
        Assert.Equal(2, builder.Builds.Count);
        Assert.Equal([null, "The build failed."], hosts.Runs.Select(options => options.SetupError));
        Assert.All(hosts.Runs, options => Assert.True(File.Exists(Path.Combine(options.OutputDirectory!, "Ui.dll"))));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("shot.png")]
    public async Task RunAsync_LibraryWithAnUnbuiltDesktopApp_BuildsTheAppAndRunsTheHostInItAsync(string? snapshot)
    {
        using TempDir dir = new();
        string view = WriteUnbuiltLibrary(dir, "Desktop");
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.Ok);
        FakeOutputBuilder builder = new(built: output =>
            _ = AppFixture.WriteAppOutput(dir, "src/Desktop/bin/Debug/net9.0", output.AppName, "Ui"));
        List<string> opened = [];

        int exitCode = await Session(hosts, builder).RunAsync(view, null, opened.Add, new SnapshotRequest(snapshot));

        Assert.Equal(0, exitCode);
        Assert.Equal([view], opened);
        string app = Path.Combine(dir.Path, "src", "Desktop");
        Assert.Equal(Path.Combine(app, "Desktop.csproj"), ProjectFinder.FindAppProject(Assert.Single(builder.Builds)));
        HostOptions options = Assert.Single(hosts.Runs);
        Assert.Equal("Desktop", options.AppAssemblyName);
        Assert.Equal(Path.Combine(app, "bin", "Debug", "net9.0"), options.OutputDirectory);
        Assert.Null(options.SetupError);
    }

    [Fact]
    public async Task RunAsync_WhenTheFirstBuildOfAnUnbuiltAppFails_ThrowsTheBuildErrorAsync()
    {
        using TempDir dir = new();
        string view = WriteUnbuiltLibrary(dir, "Desktop");
        FakeHostProcess hosts = new();

        PreviewSetupException error = await Assert.ThrowsAsync<PreviewSetupException>(
            () => Session(hosts, new FakeOutputBuilder("The build failed.")).RunAsync(view, null, _ => { }));

        Assert.Equal("The build failed.", error.Message);
        Assert.Empty(hosts.Runs);
    }

    [Fact]
    public async Task RunAsync_LibraryWithMoreThanOneUnbuiltDesktopApp_AsksForTheBuildOfOneAsync()
    {
        using TempDir dir = new();
        string view = WriteUnbuiltLibrary(dir, "Desktop", "Demo");
        FakeOutputBuilder builder = new();

        PreviewSetupException error = await Assert.ThrowsAsync<PreviewSetupException>(
            () => Session(new FakeHostProcess(), builder).RunAsync(view, null, _ => { }));

        Assert.Contains("Demo.csproj", error.Message, StringComparison.Ordinal);
        Assert.Contains("Desktop.csproj", error.Message, StringComparison.Ordinal);
        Assert.Empty(builder.Builds);
    }

    [Fact]
    public async Task RunAsync_WhenTheShellAppDoesNotBuild_ThrowsTheBuildErrorAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("repo/Repo.sln");
        _ = dir.Write("repo/src/Ui/Ui.csproj", "<Project />");
        string view = dir.Write("repo/src/Ui/Views/Main.axaml");
        HostSession session = Session(
            new FakeHostProcess(),
            new FakeOutputBuilder("The build failed."),
            new FakeBuildDisplay(),
            new ShellApps(Path.Combine(dir.Path, "shell"), new FakeProjectFactsReader(), TextWriter.Null));

        PreviewSetupException error = await Assert.ThrowsAsync<PreviewSetupException>(() => session.RunAsync(view, null, _ => { }));

        Assert.Equal("The build failed.", error.Message);
    }

    // Writes the library Ui with one view, and apps that use it. Nothing has a build. Returns the view path.
    private static string WriteUnbuiltLibrary(TempDir dir, params string[] apps)
    {
        _ = dir.Write("Repo.sln");
        _ = dir.Write("src/Ui/Ui.csproj", "<Project />");
        foreach (string app in apps)
        {
            _ = dir.Write($"src/{app}/{app}.csproj", """
                <Project><PropertyGroup><OutputType>WinExe</OutputType></PropertyGroup><ItemGroup>
                  <PackageReference Include="Avalonia.Desktop" /><ProjectReference Include="../Ui/Ui.csproj" />
                </ItemGroup></Project>
                """);
        }

        return dir.Write("src/Ui/Views/Main.axaml");
    }

    private static HostSession Session(FakeHostProcess hosts) => Session(hosts, new FakeOutputBuilder());

    private static HostSession Session(FakeHostProcess hosts, FakeOutputBuilder builder) =>
        Session(hosts, builder, new FakeBuildDisplay());

    private static HostSession Session(FakeHostProcess hosts, FakeOutputBuilder builder, FakeBuildDisplay display) =>
        Session(hosts, builder, display, new ShellApps("/none", new FakeProjectFactsReader("Not a library:"), TextWriter.Null));

    private static HostSession Session(FakeHostProcess hosts, FakeOutputBuilder builder, FakeBuildDisplay display, ShellApps shellApps) =>
        new(new PreviewTargetResolver(new FakePackageSource()), hosts, builder, shellApps, display, TextWriter.Null, SettingsFile);
}
