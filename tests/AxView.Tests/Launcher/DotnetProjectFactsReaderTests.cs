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
