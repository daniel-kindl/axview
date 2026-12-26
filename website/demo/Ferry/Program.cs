using Avalonia;
using Avalonia.Markup.Xaml;

namespace Ferry;

public class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);
}

public static class Program
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont();

    public static int Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
}
