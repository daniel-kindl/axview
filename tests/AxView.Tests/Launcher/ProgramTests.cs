using AxView.Protocol;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class ProgramTests
{
    [Fact]
    public void Main_RejectsASnapshotWithASnapshotFolder()
    {
        int exitCode = Program.Main(["Main.axaml", "--snapshot", "shot.png", "--snapshot-all", "shots"]);

        Assert.Equal((int)ExitReason.BadArguments, exitCode);
    }

    [Fact]
    public void Main_RejectsAViewModelWithoutASnapshot()
    {
        int exitCode = Program.Main(["Main.axaml", "--view-model", "Ui.MainViewModel"]);

        Assert.Equal((int)ExitReason.BadArguments, exitCode);
    }

    [Fact]
    public void Main_RejectsTheMcpModeWithAFile()
    {
        int exitCode = Program.Main(["Main.axaml", "--mcp"]);

        Assert.Equal((int)ExitReason.BadArguments, exitCode);
    }

    [Theory]
    [InlineData("--size", "Phone")]
    [InlineData("--theme", "Dark")]
    [InlineData("--size", "Phone,Tablet")]
    [InlineData("--theme", "Light,Dark")]
    [InlineData("--culture", "cs")]
    [InlineData("--culture", "cs,ar")]
    [InlineData("--tree", "tree.json")]
    [InlineData("--report", "report.json")]
    [InlineData("--compare", "saved.png")]
    public void Main_RejectsARenderFlagWithoutASnapshot(string key, string value)
    {
        int exitCode = Program.Main(["Main.axaml", key, value]);

        Assert.Equal((int)ExitReason.BadArguments, exitCode);
    }

    [Theory]
    [InlineData("--fit-content")]
    [InlineData("--check")]
    public void Main_RejectsASwitchWithoutASnapshot(string key)
    {
        int exitCode = Program.Main(["Main.axaml", key]);

        Assert.Equal((int)ExitReason.BadArguments, exitCode);
    }

    [Theory]
    [InlineData("--size", "Huge")]
    [InlineData("--theme", "Blue")]
    [InlineData("--size", "Phone,Huge")]
    [InlineData("--size", "Phone,")]
    [InlineData("--size", "Phone,phone")]
    [InlineData("--theme", "Light,Blue")]
    [InlineData("--culture", "no-such-culture")]
    [InlineData("--culture", "cs,")]
    [InlineData("--culture", "cs,CS")]
    [InlineData("--compare", "shot.png")]
    [InlineData("--compare", "./shots/../shot.png")]
    public void Main_RejectsARenderFlagWithABadValue(string key, string value)
    {
        int exitCode = Program.Main(["Main.axaml", "--snapshot", "shot.png", key, value]);

        Assert.Equal((int)ExitReason.BadArguments, exitCode);
    }

    [Theory]
    [InlineData("--snapshot", "shot.png")]
    [InlineData("--output", "bin")]
    public void Main_RejectsAnOptionWithoutAFile(string key, string value)
    {
        int exitCode = Program.Main([key, value]);

        Assert.Equal((int)ExitReason.BadArguments, exitCode);
    }

    // The choice of the view depends on the last files of the user. A script must name the file.
    [Theory]
    [InlineData("--snapshot", "shot.png")]
    [InlineData("--snapshot-all", "shots")]
    public void Main_RejectsASnapshotOfAFolder(string key, string value)
    {
        using TempDir dir = new();
        _ = dir.Write("MainView.axaml", "<UserControl />");

        Assert.Equal((int)ExitReason.BadArguments, Program.Main([dir.Path, key, value]));
    }

    [Fact]
    public void Main_AFolderWithoutAView_Fails()
    {
        using TempDir dir = new();

        Assert.Equal((int)ExitReason.SetupFailed, Program.Main([dir.Path]));
    }

    // An ignored option opens the preview window. A script that wants a snapshot then waits forever.
    [Theory]
    [InlineData("Main.axaml", "--snaphot", "shot.png")]
    [InlineData("Main.axaml", "--snapshot")]
    [InlineData("Main.axaml", "--snapshot", "--fit-content")]
    [InlineData("Main.axaml", "--snapshot", "-h")]
    [InlineData("--snapshot", "shot.png", "Main.axaml", "--size")]
    [InlineData("Main.axaml", "Other.axaml")]
    public void Main_RejectsAnArgumentThatItDoesNotUse(params string[] args)
    {
        int exitCode = Program.Main(args);

        Assert.Equal((int)ExitReason.BadArguments, exitCode);
    }
}
