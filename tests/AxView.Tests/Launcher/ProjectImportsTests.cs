using AxView.Resolution;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class ProjectImportsTests
{
    [Fact]
    public void FindAll_FilesThatImportEachOther_GivesEachFileOnce()
    {
        using TempDir dir = new();
        string first = dir.Write("A.props", """<Project><Import Project="B.props" /></Project>""");
        string second = dir.Write("B.props", """<Project><Import Project="A.props" /></Project>""");

        Assert.Equal([first, second], ProjectImports.FindAll([first]).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void FindAll_RepositoryInAFolderWithTheNameObj_GivesTheImport()
    {
        using TempDir dir = new();
        string import = dir.Write("obj/repo/Version.props", "<Project />");
        string project = dir.Write("obj/repo/Ui/Ui.csproj", """<Project><Import Project="../Version.props" /></Project>""");

        Assert.Equal([project, import], ProjectImports.FindAll([project]).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("$(Root)/Version.props", true)]
    [InlineData("$([MSBuild]::GetPathOfFileAbove('Version.props'))", true)]
    [InlineData("$(MSBuildThisFileDirectory)Version.props", false)]
    [InlineData("Version.props", false)]
    public void HasUnknown_TellsIfOnlyMsBuildKnowsAnImport(string import, bool expected)
    {
        using TempDir dir = new();
        string project = dir.Write("Ui.csproj", $"""<Project><Import Project="{import}" /></Project>""");

        Assert.Equal(expected, ProjectImports.HasUnknown([project]));
    }

    // A build can write such a file each time. The shell app would then be too old in each session.
    [Theory]
    [InlineData("obj/Version.props")]
    [InlineData("$(Unknown)/Version.props")]
    [InlineData("missing/Version.props")]
    [InlineData("")]
    public void FindAll_SkipsAnImport(string import)
    {
        using TempDir dir = new();
        _ = dir.Write("obj/Version.props", "<Project />");
        string project = dir.Write("Ui.csproj", $"""<Project><Import Project="{import}" /></Project>""");

        Assert.Equal([project], ProjectImports.FindAll([project]));
    }
}
