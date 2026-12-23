using AxView.Building;
using AxView.Resolution;

namespace AxView.Tests.Launcher;

public sealed class DotnetProjectFactsReaderTests
{
    [Theory]
    [InlineData("net11.0", "", "net11.0", "12.2.1")]
    [InlineData("", "net8.0;net10.0-android;netstandard2.0;net10.0;net48", "net10.0", "12.1.0")]
    [InlineData("netstandard2.0", "", "net9.0", "11.3.0")]
    [InlineData("", "netstandard2.0;netstandard2.1", "net9.0", "11.3.0")]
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

    private static string ReadAssets(string path)
    {
        Assert.Equal(Path.Combine("obj", "project.assets.json"), path);
        return """
            { "targets": {
              ".NETStandard,Version=v2.0": { "Avalonia/11.3.0": {} },
              "net8.0": { "Avalonia/11.0.0": {} },
              "net10.0": { "Avalonia.Skia/12.2.0": {}, "Avalonia/12.1.0": {} },
              "net11.0": { "Avalonia/12.2.1": {} } } }
            """;
    }

    // The SDK of the library builds the shell app. Thus a library for .NET Standard gets the framework of that SDK, here .NET 9.
    // MSBuild gives an empty ProjectAssetsFile for a project with more than one framework. Thus the reader must not use it.
    private static string Properties(string framework, string frameworks) =>
        $$"""{ "Properties": { "TargetFramework": "{{framework}}", "TargetFrameworks": "{{frameworks}}", "MSBuildProjectExtensionsPath": "obj", "BundledNETCoreAppTargetFrameworkVersion": "9.0" } }""";
}
