extern alias host;

using Avalonia.Headless.XUnit;
using Avalonia.Styling;

using AxView.Tests.Fixtures;

using host::AxView.Host.Rendering;
using host::AxView.Host.Startup;
using host::AxView.Host.UI;
using host::AxView.Protocol;

namespace AxView.Tests.Host;

/// <summary>The preview window chrome tests that compare the host chrome with the launcher chrome.</summary>
/// <remarks>The launcher uses Avalonia 12. AxView.Host11.Tests does not compile this file.</remarks>
public sealed class PreviewWindowChromeTests
{
    private const string TextBlockXaml = """<TextBlock xmlns="https://github.com/avaloniaui" Text="Hello" />""";

    [AvaloniaFact]
    public void PreviewWindow_TakesEachBrushFromTheChromeStyle()
    {
        using TempDir view = new();
        string file = view.Write("Views/Main.axaml", TextBlockXaml);
        HostOptions options = new(file, view.Path, "AxView.Tests", null, "Loader.dll", null, null);
        ProjectSet projects = ProjectSet.Load(options);
        AppStyles appStyles = new(AppStylesCopy.None, () => AppStylesCopy.None, projects.CreateRenderers(DesignServices.None));

        PreviewWindow window = new(options, projects, [], DesignServices.None, appStyles) { RequestedThemeVariant = ThemeVariant.Dark };

        ChromeBrushes.AssertFromChromeStyle(window, ThemeVariant.Dark);
    }
}
