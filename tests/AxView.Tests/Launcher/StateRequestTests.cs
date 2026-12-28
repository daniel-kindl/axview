using AxView.Protocol;

namespace AxView.Tests.Launcher;

public sealed class StateRequestTests
{
    [Fact]
    public void Parse_ReadsTheStateInAnyCase_AndKeepsTheElement() =>
        Assert.Equal(new StateRequest(ElementState.PointerOver, "Save: all"), StateRequest.Parse("pointerover:Save: all"));

    [Theory]
    [InlineData("Pressed")]
    [InlineData("Pressed:")]
    [InlineData("Pressed: ")]
    [InlineData("Hidden:btnSave")]
    [InlineData("1:btnSave")]
    public void Parse_RejectsABadText(string text) => Assert.Throws<ArgumentException>(() => StateRequest.Parse(text));
}
