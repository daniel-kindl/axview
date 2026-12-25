using System.Text.Json;

using AxView.Resolution;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class ProjectReferencesTests
{
    [Fact]
    public void FindDirectories_FollowsTheProjectReferencesOfAProject()
    {
        using TempDir dir = new();
        string ui = dir.Write("src/Ui/Ui.csproj", References("../Core/Core.csproj"));
        _ = dir.Write("src/Core/Core.csproj", "<Project />");

        IReadOnlyList<string> directories = ProjectReferences.FindDirectories([ui]);

        Assert.Equal([Path.Combine(dir.Path, "src", "Core")], directories);
    }

    [Fact]
    public void FindDirectories_FollowsTheReferencesOfAReference()
    {
        using TempDir dir = new();
        string ui = dir.Write("src/Ui/Ui.csproj", References("../Core/Core.csproj"));
        _ = dir.Write("src/Core/Core.csproj", References("../Common/Common.csproj"));
        _ = dir.Write("src/Common/Common.csproj", "<Project />");

        IReadOnlyList<string> directories = ProjectReferences.FindDirectories([ui]);

        Assert.Equal([Path.Combine(dir.Path, "src", "Core"), Path.Combine(dir.Path, "src", "Common")], directories);
    }

    [Fact]
    public void FindDirectories_ListsAProjectOnce_AndNotTheProjectsThatItStartsFrom()
    {
        using TempDir dir = new();
        string app = dir.Write("src/App/App.csproj", References("../Ui/Ui.csproj", "../Core/Core.csproj"));
        string ui = dir.Write("src/Ui/Ui.csproj", References("../Core/Core.csproj"));
        _ = dir.Write("src/Core/Core.csproj", References("../Ui/Ui.csproj"));

        IReadOnlyList<string> directories = ProjectReferences.FindDirectories([app, ui]);

        Assert.Equal([Path.Combine(dir.Path, "src", "Core")], directories);
    }

    [Fact]
    public void FindDirectories_SkipsAReferenceWithoutAFile()
    {
        using TempDir dir = new();
        string ui = dir.Write("src/Ui/Ui.csproj", References("../Missing/Missing.csproj"));

        IReadOnlyList<string> directories = ProjectReferences.FindDirectories([ui]);

        Assert.Empty(directories);
    }

    [Fact]
    public void FindDirectories_AcceptsABackslashInTheInclude()
    {
        using TempDir dir = new();
        string ui = dir.Write("src/Ui/Ui.csproj", References(@"..\Core\Core.csproj"));
        _ = dir.Write("src/Core/Core.csproj", "<Project />");

        IReadOnlyList<string> directories = ProjectReferences.FindDirectories([ui]);

        Assert.Equal([Path.Combine(dir.Path, "src", "Core")], directories);
    }

    // Only MSBuild knows the value of a property. NuGet writes the references that MSBuild found to the obj folder.
    // The restore can use another path of the same repository.
    [Theory]
    [InlineData("$(Root)/Core/Core.csproj", "repo")]
    [InlineData("../C*/*.csproj", "repo")]
    [InlineData("$(Root)/Core/Core.csproj", "link")]
    public void FindDirectories_ReferenceThatOnlyMsBuildKnows_ComesFromTheRestore(string include, string restoredFolder)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows() && restoredFolder == "link", "Windows keeps the links.");
        using TempDir dir = new();
        string ui = dir.Write("repo/Ui/Ui.csproj", References(include));
        _ = dir.Write("repo/Core/Core.csproj", "<Project />");
        string restored = Path.Combine(dir.Path, restoredFolder);
        if (restoredFolder == "link")
        {
            _ = Directory.CreateSymbolicLink(restored, Path.Combine(dir.Path, "repo"));
        }

        string restoredUi = Path.Combine(restored, "Ui", "Ui.csproj");
        Dictionary<string, object> references = new() { [Path.Combine(restored, "Core", "Core.csproj")] = new { } };
        object project = new { restore = new { projectPath = restoredUi, frameworks = new { net10 = new { projectReferences = references } } } };
        _ = dir.Write(
            "repo/Ui/obj/Ui.csproj.nuget.dgspec.json",
            JsonSerializer.Serialize(new { projects = new Dictionary<string, object> { [restoredUi] = project } }));

        Assert.Equal([Path.Combine(dir.Path, "repo", "Core")], ProjectReferences.FindDirectories([ui]));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{ "projects": { "Ui.csproj": { "restore": 1 } } }""")]
    [InlineData("""{ "projects": { "Ui.csproj": { "restore": { "projectPath": "Ui.csproj" } } } }""")]
    public void FindDirectories_DamagedRestoreFile_SkipsTheReference(string text)
    {
        using TempDir dir = new();
        string ui = dir.Write("Ui/Ui.csproj", References("$(Root)/Core/Core.csproj"));
        _ = dir.Write("Ui/obj/Ui.csproj.nuget.dgspec.json", text);

        Assert.Empty(ProjectReferences.FindDirectories([ui]));
    }

    private static string References(params string[] includes) =>
        $"<Project>{string.Concat(includes.Select(i => $"<ItemGroup><ProjectReference Include='{i}' /></ItemGroup>"))}</Project>";
}
