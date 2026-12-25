extern alias host;

using System.Xml.Linq;

using Avalonia.Controls;

using AxView.Tests.Fixtures;

using host::AxView.Host.Rendering;
using host::AxView.Protocol;

namespace AxView.Tests.Host;

public sealed class IncludeFilesTests
{
    [Fact]
    public void FindSource_ProjectFoldersThatDifferInCase_GivesTheProjectOfTheFile()
    {
        if (FilePaths.Comparison == StringComparison.OrdinalIgnoreCase)
        {
            // The two folders are one folder on this operating system.
            return;
        }

        using TempDir dir = new();
        string view = dir.Write("ui/Views/Main.axaml");
        PreviewRenderer upper = new(typeof(Button).Assembly, Path.Combine(dir.Path, "UI"), DesignServices.None);
        PreviewRenderer lower = new(typeof(IncludeFilesTests).Assembly, Path.Combine(dir.Path, "ui"), DesignServices.None);
        IncludeFiles files = new([upper, lower]);

        (PreviewRenderer Project, string Path)? source = files.FindSource(new XElement("StyleInclude", new XAttribute("Source", "/Main.axaml")), view);

        Assert.Same(lower, source?.Project);
    }
}
