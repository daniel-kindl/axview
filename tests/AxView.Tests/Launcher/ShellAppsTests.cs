using System.Xml.Linq;

using AxView.Building;
using AxView.Resolution;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class ShellAppsTests
{
    [Fact]
    public async Task OpenAsync_WritesAProjectThatReferencesTheLibraryAndItsAvaloniaVersionAsync()
    {
        using TempDir dir = new();
        string library = dir.Write("R&D/Ui.csproj", "<Project />");

        AppOutput output = await OpenAsync(dir, new FakeProjectFactsReader(), library);

        XDocument document = XDocument.Load(ProjectFinder.FindAppProject(output));
        Assert.Equal(library, document.Descendants("ProjectReference").Single().Attribute("Include")?.Value);
        Assert.Equal("net10.0", document.Descendants("TargetFramework").Single().Value);
        Assert.All(document.Descendants("PackageReference"), package => Assert.Equal("11.3.22", package.Attribute("Version")?.Value));
    }

    [Fact]
    public async Task OpenAsync_EscapesTheMsBuildCharactersOfThePathAsync()
    {
        using TempDir dir = new();
        string library = dir.Write("100% (a;b) $c/Ui.csproj", "<Project />");

        AppOutput output = await OpenAsync(dir, new FakeProjectFactsReader(), library);

        XDocument document = XDocument.Load(ProjectFinder.FindAppProject(output));
        string? include = document.Descendants("ProjectReference").Single().Attribute("Include")?.Value;
        Assert.EndsWith("100%25 %28a%3Bb%29 %24c" + Path.DirectorySeparatorChar + "Ui.csproj", include, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OpenAsync_CopiesTheNearestGlobalJsonOfTheLibraryAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("repo/global.json", "{ }");
        string library = dir.Write("repo/src/Ui.csproj", "<Project />");

        AppOutput output = await OpenAsync(dir, new FakeProjectFactsReader(), library);

        string shell = Path.GetDirectoryName(ProjectFinder.FindAppProject(output))!;
        Assert.Equal("{ }", await File.ReadAllTextAsync(Path.Combine(shell, "global.json"), TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("src/Ui/Ui.csproj")]
    [InlineData("Directory.Packages.props")]
    [InlineData("src/Core/Core.csproj")]
    public async Task OpenAsync_AfterAChangeOfAProjectFile_MakesTheShellAppAgainAsync(string changedFile)
    {
        using TempDir dir = new();
        string library = WriteRepository(dir);
        FakeProjectFactsReader facts = new();
        int builds = 0;
        void Build(AppOutput output) => builds += WriteOutput(dir, output);
        _ = await OpenAsync(dir, facts, library, Build);
        _ = await OpenAsync(dir, facts, library, Build);
        int buildsBefore = builds;

        File.SetLastWriteTimeUtc(Path.Combine(dir.Path, changedFile), DateTime.UtcNow.AddHours(1));
        _ = await OpenAsync(dir, facts, library, Build);

        Assert.Equal(1, buildsBefore);
        Assert.Equal(2, builds);
        Assert.Equal(2, facts.Reads.Count);
    }

    [Fact]
    public async Task OpenAsync_AfterAChangeOfTheIncludesOfTheAppFile_MakesTheShellAppAgainAsync()
    {
        using TempDir dir = new();
        string library = WriteRepository(dir);
        FakeProjectFactsReader facts = new();
        _ = await OpenAsync(dir, facts, library, output => _ = WriteOutput(dir, output));

        string app = dir.Write("src/Mobile/App.axaml", """<Application><StyleInclude Source="avares://Ui/Theme.axaml" /></Application>""");
        File.SetLastWriteTimeUtc(app, DateTime.UtcNow.AddHours(-1));
        AppOutput output = await OpenAsync(dir, facts, library);

        string shell = Path.GetDirectoryName(ProjectFinder.FindAppProject(output))!;
        string code = await File.ReadAllTextAsync(Path.Combine(shell, "App.cs"), TestContext.Current.CancellationToken);
        Assert.Contains("avares://Ui/Theme.axaml", code, StringComparison.Ordinal);
        Assert.Equal(2, facts.Reads.Count);
    }

    [Fact]
    public async Task OpenAsync_AfterABuildThatFailed_KeepsTheOldOutputAndBuildsAgainAsync()
    {
        using TempDir dir = new();
        string library = WriteRepository(dir);
        FakeProjectFactsReader facts = new();
        AppOutput output = await OpenAsync(dir, facts, library, built => _ = WriteOutput(dir, built));
        string assembly = Path.Combine(output.Directory, "Ui.dll");
        File.SetLastWriteTimeUtc(library, DateTime.UtcNow.AddSeconds(-1));
        File.SetLastWriteTimeUtc(ProjectFinder.FindAppProject(output), DateTime.UtcNow.AddSeconds(-2));
        File.SetLastWriteTimeUtc(Path.Combine(output.Directory, "AxView.Shell.dll"), DateTime.UtcNow.AddSeconds(-1));

        _ = await Assert.ThrowsAsync<PreviewSetupException>(
            () => OpenAsync(dir, facts, library, _ => throw new PreviewSetupException("The build failed.")));
        bool isKept = File.Exists(assembly);
        int builds = 0;
        _ = await OpenAsync(dir, facts, library, _ => builds++);

        Assert.True(isKept);
        Assert.Equal(1, builds);
    }

    [Theory]
    [InlineData("")]
    [InlineData("<Project />")]
    public async Task OpenAsync_DamagedShellProject_MakesTheShellAppAgainAsync(string text)
    {
        using TempDir dir = new();
        string library = WriteRepository(dir);
        FakeProjectFactsReader facts = new();
        AppOutput output = await OpenAsync(dir, facts, library, built => _ = WriteOutput(dir, built));
        await File.WriteAllTextAsync(ProjectFinder.FindAppProject(output), text, TestContext.Current.CancellationToken);

        AppOutput repaired = await OpenAsync(dir, facts, library);

        Assert.Equal(output, repaired);
        Assert.Equal(2, facts.Reads.Count);
    }

    [Fact]
    public async Task OpenAsync_WhileAnotherSessionBuilds_WaitsForItAndUsesItsOutputAsync()
    {
        using TempDir dir = new();
        string library = WriteRepository(dir);
        FakeProjectFactsReader facts = new();
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using StringWriter log = new();
        Task<AppOutput> first = Shells(dir, facts, TextWriter.Null).OpenAsync(library, mustBuild: false, async output =>
        {
            started.SetResult();
            await finished.Task;
            _ = WriteOutput(dir, output);
        }, TestContext.Current.CancellationToken);
        await started.Task;

        bool isBuiltAgain = false;
        Task<AppOutput> second = Shells(dir, facts, log).OpenAsync(library, mustBuild: false, _ =>
        {
            isBuiltAgain = true;
            return Task.CompletedTask;
        }, TestContext.Current.CancellationToken);
        bool isWaiting = !second.IsCompleted;
        finished.SetResult();

        Assert.Equal(await first, await second);
        Assert.True(isWaiting);
        Assert.False(isBuiltAgain);
        Assert.Contains("waits", log.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task OpenAsync_CanceledWhileAnotherSessionBuilds_StopsTheWaitAsync()
    {
        using TempDir dir = new();
        string library = WriteRepository(dir);
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
        FakeProjectFactsReader facts = new();
        Task<AppOutput> first = Shells(dir, facts, TextWriter.Null).OpenAsync(library, mustBuild: false, _ =>
        {
            started.SetResult();
            return finished.Task;
        }, TestContext.Current.CancellationToken);
        await started.Task;
        using CancellationTokenSource closed = new();
        Task<AppOutput> second = Shells(dir, facts, TextWriter.Null).OpenAsync(library, mustBuild: false, _ => Task.CompletedTask, closed.Token);

        await closed.CancelAsync();
        PreviewSetupException error = await Assert.ThrowsAsync<PreviewSetupException>(
            () => second.WaitAsync(FakeWindowHost.Limit, TestContext.Current.CancellationToken));
        finished.SetResult();
        _ = await first;

        Assert.Contains("canceled", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("../../build/Avalonia.props")]
    [InlineData("$(MSBuildThisFileDirectory)..\\..\\build\\Avalonia.props")]
    [InlineData("$(MSBuildThisFileDirectory)/../../build/Avalonia.props")]
    [InlineData("../../build/A*.props")]
    public async Task OpenAsync_AfterAChangeOfAnImportOfAnImport_MakesTheShellAppAgainAsync(string import)
    {
        using TempDir dir = new();
        string versions = dir.Write("build/Versions.props", "<Project />");
        _ = dir.Write("build/Avalonia.props", """<Project><Import Project="Versions.props" /></Project>""");
        string library = dir.Write("src/Ui/Ui.csproj", $"""<Project><Import Project="{import}" /><Import Project="$(Unknown)/a.props" /></Project>""");
        foreach (string file in Directory.EnumerateFiles(dir.Path, "*", SearchOption.AllDirectories))
        {
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddHours(-1));
        }

        FakeProjectFactsReader facts = new();
        _ = await OpenAsync(dir, facts, library, output => WriteOutput(dir, output));
        _ = await OpenAsync(dir, facts, library, output => WriteOutput(dir, output));
        int readsBeforeTheChange = facts.Reads.Count;
        File.SetLastWriteTimeUtc(versions, DateTime.UtcNow.AddHours(1));

        _ = await OpenAsync(dir, facts, library, output => WriteOutput(dir, output));

        Assert.Equal(1, readsBeforeTheChange);
        Assert.Equal(2, facts.Reads.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OpenAsync_AfterAChangeOfAnImportThatOnlyMsBuildKnows_MakesTheShellAppAgainAsync(bool isDeleted)
    {
        using TempDir dir = new();
        string versions = dir.Write("build/Versions.props", "<Project />");
        string library = dir.Write("src/Ui/Ui.csproj", """<Project><Import Project="$(Root)/build/Versions.props" /></Project>""");
        foreach (string file in Directory.EnumerateFiles(dir.Path, "*", SearchOption.AllDirectories))
        {
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddHours(-1));
        }

        FakeProjectFactsReader facts = new() { ImportedFiles = [library, versions] };
        _ = await OpenAsync(dir, facts, library, output => WriteOutput(dir, output));
        _ = await OpenAsync(dir, facts, library, output => WriteOutput(dir, output));
        int readsBeforeTheChange = facts.Reads.Count;
        if (isDeleted)
        {
            File.Delete(versions);
        }
        else
        {
            File.SetLastWriteTimeUtc(versions, DateTime.UtcNow.AddHours(1));
        }

        _ = await OpenAsync(dir, facts, library, output => WriteOutput(dir, output));

        Assert.Equal(1, readsBeforeTheChange);
        Assert.Equal(2, facts.Reads.Count);
    }

    // The old output of the previous framework must not count as the output of the new one.
    [Fact]
    public async Task OpenAsync_AfterANewFrameworkThatDidNotBuild_BuildsAgainAsync()
    {
        using TempDir dir = new();
        string library = WriteRepository(dir);
        FakeProjectFactsReader facts = new();
        _ = await OpenAsync(dir, facts, library, built => _ = WriteOutput(dir, built));
        facts.Framework = "net11.0";
        File.SetLastWriteTimeUtc(library, DateTime.UtcNow.AddMilliseconds(1));
        _ = await Assert.ThrowsAsync<PreviewSetupException>(
            () => OpenAsync(dir, facts, library, _ => throw new PreviewSetupException("The build failed.")));
        int builds = 0;

        AppOutput output = await OpenAsync(dir, facts, library, _ => builds++);

        Assert.Equal(1, builds);
        Assert.Equal("net11.0", Path.GetFileName(output.Directory));
    }

    [Fact]
    public async Task OpenAsync_BrokenProjectFile_GivesASetupErrorAsync()
    {
        using TempDir dir = new();
        string library = dir.Write("src/Ui.csproj", "<Project");

        PreviewSetupException error = await Assert.ThrowsAsync<PreviewSetupException>(
            () => OpenAsync(dir, new FakeProjectFactsReader(), library));

        Assert.Contains(library, error.Message, StringComparison.Ordinal);
    }

    private static string WriteRepository(TempDir dir)
    {
        _ = dir.Write("Repo.sln");
        _ = dir.Write("Directory.Packages.props", "<Project />");
        _ = dir.Write("src/Core/Core.csproj", "<Project />");
        _ = dir.Write("src/Mobile/Mobile.csproj", """<Project><ItemGroup><ProjectReference Include="../Ui/Ui.csproj" /></ItemGroup></Project>""");
        string library = dir.Write(
            "src/Ui/Ui.csproj", """<Project><ItemGroup><ProjectReference Include="../Core/Core.csproj" /></ItemGroup></Project>""");
        foreach (string file in Directory.EnumerateFiles(dir.Path, "*", SearchOption.AllDirectories))
        {
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddHours(-1));
        }

        return library;
    }

    private static int WriteOutput(TempDir dir, AppOutput output)
    {
        _ = AppFixture.WriteAppOutput(dir, Path.GetRelativePath(dir.Path, output.Directory), output.AppName, "Ui");
        File.SetLastWriteTimeUtc(Path.Combine(output.Directory, output.AppName + ".dll"), DateTime.UtcNow.AddSeconds(1));
        return 1;
    }

    private static Task<AppOutput> OpenAsync(TempDir dir, FakeProjectFactsReader facts, string library, Action<AppOutput>? build = null) =>
        Shells(dir, facts, TextWriter.Null).OpenAsync(library, mustBuild: false, output =>
        {
            build?.Invoke(output);
            return Task.CompletedTask;
        }, TestContext.Current.CancellationToken);

    private static ShellApps Shells(TempDir dir, FakeProjectFactsReader facts, TextWriter log) =>
        new(Path.Combine(dir.Path, "shell"), facts, log);
}
