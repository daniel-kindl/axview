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
