extern alias host;

using System.Reflection;

using Avalonia.Headless.XUnit;
using Avalonia.Styling;

using host::AxView.Host.Startup;

namespace AxView.Tests.Host;

public sealed class ChromeThemeTests
{
    [AvaloniaFact]
    public void Load_FluentInTheDeps_GivesTheFluentTheme()
    {
        IStyle? theme = ChromeTheme.Load();

        Assert.Equal("Avalonia.Themes.Fluent.FluentTheme", theme?.GetType().FullName);
    }

    // The output has the theme, but not an assembly that the theme needs. Only the search for the type then fails.
    [Fact]
    public void Load_ThemeWithoutAnAssemblyThatItNeeds_SkipsTheTheme()
    {
        List<string> names = [];

        IStyle? theme = ChromeTheme.Load(name =>
        {
            names.Add(name);
            return new IncompleteAssembly();
        });

        Assert.Null(theme);
        Assert.Equal(["Avalonia.Themes.Fluent", "Avalonia.Themes.Simple"], names);
    }

    private sealed class IncompleteAssembly : Assembly
    {
        public override Type GetType(string name) => throw new FileNotFoundException("The output has no Avalonia.Missing.");
    }
}
