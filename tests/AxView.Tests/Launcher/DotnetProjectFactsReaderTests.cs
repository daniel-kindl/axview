using Avalonia;

using AxView.Building;
using AxView.Resolution;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class DotnetProjectFactsReaderTests
{
    [Theory]
    [InlineData("net11.0", "", "net11.0", "12.2.1")]
    [InlineData("", "net8.0;net10.0-android;netstandard2.0;net10.0;net48", "net10.0", "12.1.0")]
    [InlineData("netstandard2.0", "", "net10.0", "12.1.0")]
    [InlineData("", "netstandard2.0;netstandard2.1", "net10.0", "12.1.0")]
    public void Parse_SelectsTheNewestFrameworkForADesktopAppAndItsAvaloniaVersion(
        string framework, string frameworks, string expectedFramework, string expectedVersion)
    {
        ProjectFacts facts = DotnetProjectFactsReader.Parse("Ui.csproj", Properties(framework, frameworks), ReadAssets);

        Assert.Equal(new ProjectFacts(expectedFramework, expectedVersion), facts);
    }

    [Fact]
    public void Parse_ProjectForAndroidOnly_TellsTheFramework()
    {
        PreviewSetupException error = Assert.Throws<PreviewSetupException>(
            () => DotnetProjectFactsReader.Parse("Ui.csproj", Properties("net11.0-android", string.Empty), ReadAssets));

        Assert.Contains("net11.0-android", error.Message, StringComparison.Ordinal);
    }

    // The SDK of the library builds the shell app. An older SDK cannot build a later .NET.
    [Fact]
    public void Parse_StandardLibraryWithAnOlderSdk_GivesTheFrameworkOfTheSdk()
    {
        ProjectFacts facts = DotnetProjectFactsReader.Parse("Ui.csproj", Properties("netstandard2.0", string.Empty, "9.0"), ReadAssets);

        Assert.Equal("net9.0", facts.TargetFramework);
    }

    // A real restore and a real evaluation. MSBuild writes the two hyphens of the folder as two underscores.
    [Fact]
    public async Task ReadAsync_ImportWithAProperty_GivesTheImportedFileAsync()
    {
        using TempDir dir = new();
        string version = dir.Write("my--repo/build/Version.props", "<Project />");
        string avalonia = typeof(Application).Assembly.GetName().Version!.ToString(3);
        string project = dir.Write("my--repo/Ui/Ui.csproj", $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <Root>$(MSBuildThisFileDirectory)../</Root>
              </PropertyGroup>
              <Import Project="$(Root)build/Version.props" />
              <ItemGroup><PackageReference Include="Avalonia" Version="{avalonia}" /></ItemGroup>
            </Project>
            """);

        ProjectFacts facts = await new DotnetProjectFactsReader().ReadAsync(project, TestContext.Current.CancellationToken);

        Assert.Equal(avalonia, facts.AvaloniaVersion);
        Assert.Contains(version, facts.ImportedFiles);
        Assert.DoesNotContain(facts.ImportedFiles, file => file.EndsWith(".nuget.g.props", StringComparison.Ordinal));
    }

    // A real MSBuild that would wait for a minute.
    [Fact]
    public async Task ReadAsync_Canceled_StopsMsBuildAsync()
    {
        using TempDir dir = new();
        string started = Path.Combine(dir.Path, "started.txt");
        string wait = OperatingSystem.IsWindows() ? "ping -n 60 127.0.0.1" : "sleep 60";
        string project = dir.Write("Ui.csproj", $"""
            <Project>
              <Target Name="Restore">
                <WriteLinesToFile File="{started}" Lines="started" />
                <Exec Command="{wait}" />
              </Target>
            </Project>
            """);
        using CancellationTokenSource closed = new();
        Task<ProjectFacts> read = new DotnetProjectFactsReader().ReadAsync(project, closed.Token);
        while (!File.Exists(started) && !read.IsCompleted)
        {
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }

        await closed.CancelAsync();
        PreviewSetupException error = await Assert.ThrowsAsync<PreviewSetupException>(
            () => read.WaitAsync(FakeWindowHost.Limit, TestContext.Current.CancellationToken));

        Assert.Contains("canceled", error.Message, StringComparison.Ordinal);
    }

    // MSBuild cannot start in a missing folder. The start would give another error.
    [Fact]
    public async Task ReadAsync_AlreadyCanceled_DoesNotStartMsBuildAsync()
    {
        using TempDir dir = new();
        string project = Path.Combine(dir.Path, "none", "Ui.csproj");

        PreviewSetupException error = await Assert.ThrowsAsync<PreviewSetupException>(
            () => new DotnetProjectFactsReader().ReadAsync(project, new CancellationToken(canceled: true)));

        Assert.Contains("canceled", error.Message, StringComparison.Ordinal);
    }

    // MSBuild writes the full path of each imported file in a comment.
    [Fact]
    public void ParseImports_GivesTheFilesOfThePreprocessedProject_WithoutTheObjFolder()
    {
        using TempDir dir = new();
        string project = dir.Write("Ui/Ui.csproj");
        string version = dir.Write("build/Version.props");
        string generated = dir.Write("Ui/obj/Ui.csproj.nuget.g.props");
        string text = $"""
            <?xml version="1.0" encoding="utf-8"?>
            <!--
            ============================
            {project}
            ============================
            -->
            <Project>
              <!--
            ============================
              <Import Project="$(Root)/Version.props">

            {version}
            ============================
            -->
              <!--
            ============================
            {generated}
            ============================
            -->
              <Root>{Path.Combine(dir.Path, "missing.props")}</Root>
            </Project>
            """;

        Assert.Equal([project, version], DotnetProjectFactsReader.ParseImports(project, text));
    }

    private static string ReadAssets(string path)
    {
        Assert.Equal(Path.Combine("obj", "project.assets.json"), path);
        return """
            { "targets": {
              "net8.0": { "Avalonia/11.0.0": {} },
              "net10.0": { "Avalonia.Skia/12.2.0": {}, "Avalonia/12.1.0": {} },
              "net11.0": { "Avalonia/12.2.1": {} } } }
            """;
    }

    // MSBuild gives an empty ProjectAssetsFile for a project with more than one framework. Thus the reader must not use it.
    private static string Properties(string framework, string frameworks, string sdkVersion = "10.0") => $$"""
        { "Properties": {
          "TargetFramework": "{{framework}}", "TargetFrameworks": "{{frameworks}}", "MSBuildProjectExtensionsPath": "obj",
          "BundledNETCoreAppTargetFrameworkVersion": "{{sdkVersion}}" } }
        """;
}
