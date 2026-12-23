extern alias host;

using AxView.Tests.Fixtures;

using host::AxView.Host.Rendering;

namespace AxView.Tests.Host;

public sealed class DesignDataContextTests
{
    // The line of a load error comes from the changed text.
    [Theory]
    [InlineData(typeof(FixtureViewModel))]
    [InlineData(null)]
    public void PrepareForLoader_InstanceOnMoreThanOneLine_KeepsTheLineOfTheNextElement(Type? type)
    {
        const string Xaml = """
            <UserControl xmlns:vm="using:AxView.Tests.Fixtures"
                         d:DataContext="{d:DesignInstance
                             Type=vm:FixtureViewModel,
                             IsDesignTimeCreatable=True}">
              <TextBlock />
            </UserControl>
            """;

        string prepared = DesignDataContext.PrepareForLoader(Xaml, (_, _) => type);

        Assert.DoesNotContain("d:DesignInstance", prepared, StringComparison.Ordinal);
        Assert.Equal(LineOf(Xaml, "<TextBlock"), LineOf(prepared, "<TextBlock"));
    }

    private static int LineOf(string text, string part) => text[..text.IndexOf(part, StringComparison.Ordinal)].Count(c => c == '\n');
}
