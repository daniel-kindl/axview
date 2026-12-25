extern alias host;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;

using AxView.Tests.Fixtures;

using host::AxView.Host.Rendering;
using host::AxView.Host.Startup;
using host::AxView.Protocol;

namespace AxView.Tests.Host;

public sealed class ProjectPreviewTests
{
    private const string ViewAssembly = "AxView.Tests";
    private const string TextBlockXaml = """<TextBlock xmlns="https://github.com/avaloniaui" Text="Hello" />""";
    private static readonly TimeSpan stopTimeout = TimeSpan.FromSeconds(3);

    [AvaloniaFact]
    public void CodeChange_InAReferencedProject_RequestsARebuildOfTheShownFile()
    {
        using TempDir view = new();
        using TempDir library = new();
        string file = view.Write("Views/Main.axaml", TextBlockXaml);
        string code = library.Write("Library.cs", "class Library { }");
        using ProjectPreview preview = Create(Options(view, file, library));
        preview.Show(file);

        File.WriteAllText(code, "class Library { int value; }");

        HandOff request = Assert.IsType<HandOff>(WaitForStop(preview));
        Assert.Equal(ExitReason.Rebuild, request.Reason);
        Assert.Equal(Path.GetFullPath(file), request.NextFile);
    }

    [AvaloniaFact]
    public void CodeFile_RenamedToAnotherExtension_RequestsARebuild()
    {
        using TempDir view = new();
        using TempDir library = new();
        string file = view.Write("Views/Main.axaml", TextBlockXaml);
        string code = library.Write("Library.cs", "class Library { }");
        using ProjectPreview preview = Create(Options(view, file, library));
        preview.Show(file);

        File.Move(code, code + ".off");

        HandOff request = Assert.IsType<HandOff>(WaitForStop(preview));
        Assert.Equal(ExitReason.Rebuild, request.Reason);
    }

    [AvaloniaFact]
    public void Open_FileOfAnotherProject_SavesAHandOffToThatFile()
    {
        using TempDir view = new();
        using TempDir other = new();
        string file = view.Write("Views/Main.axaml", TextBlockXaml);
        string otherFile = other.Write("Views/Other.axaml", TextBlockXaml);
        using ProjectPreview preview = Create(Options(view, file));
        preview.Show(file);
        HandOff? request = null;
        preview.StopRequested += (_, e) => request = e;

        preview.Open(otherFile);

        Assert.NotNull(request);
        Assert.Equal(ExitReason.SwitchProject, request.Reason);
        Assert.Equal(Path.GetFullPath(otherFile), request.NextFile);
        Assert.Equal(request, HandOff.Take(Path.Combine(view.Path, "hand-off.json"), (int)request.Reason));
    }

    // A new host would lose the app output of --output.
    [AvaloniaFact]
    public void Open_FileOfTheProjectThroughALink_ShowsTheFileOfTheProject()
    {
        if (OperatingSystem.IsWindows())
        {
            // Windows keeps the links.
            return;
        }

        using TempDir view = new();
        using TempDir links = new();
        string file = view.Write("Views/Main.axaml", TextBlockXaml);
        string otherFile = view.Write("Views/Other.axaml", TextBlockXaml);
        string link = Path.Combine(links.Path, "link");
        _ = Directory.CreateSymbolicLink(link, view.Path);
        using ProjectPreview preview = Create(Options(view, file));
        preview.RefreshCatalog();
        preview.Show(file);
        HandOff? request = null;
        preview.StopRequested += (_, e) => request = e;

        preview.Open(Path.Combine(link, "Views", "Other.axaml"));

        Assert.Null(request);
        Assert.Equal(otherFile, preview.FilePath);
    }

    [AvaloniaFact]
    public void Open_FileOfAnotherProjectWithoutHandOff_GivesAnError()
    {
        using TempDir view = new();
        using TempDir other = new();
        string file = view.Write("Views/Main.axaml", TextBlockXaml);
        string otherFile = other.Write("Views/Other.axaml", TextBlockXaml);
        using ProjectPreview preview = Create(Options(view, file) with { HandOffFile = null });
        preview.Show(file);
        bool isStopRequested = false;
        string? error = null;
        preview.StopRequested += (_, _) => isStopRequested = true;
        preview.Failed += (_, message) => error = message;

        preview.Open(otherFile);

        Assert.False(isStopRequested);
        Assert.NotNull(error);
        Assert.Contains("another project", error, StringComparison.Ordinal);
        Assert.Equal(Path.GetFullPath(file), preview.FilePath);
    }

    [AvaloniaFact]
    public void Show_AnotherFileAndBack_KeepsTheViewModelOfTheFile()
    {
        using TempDir view = new();
        string first = view.Write("Views/First.axaml", TextBlockXaml);
        string second = view.Write("Views/Second.axaml", TextBlockXaml);
        using ProjectPreview preview = Create(Options(view, first));
        preview.Show(first);
        preview.SelectViewModel(typeof(FixtureOtherViewModel));

        preview.Show(second);
        string? secondViewModel = preview.ViewModelName;
        preview.Show(first);

        Assert.Null(secondViewModel);
        Assert.Equal(typeof(FixtureOtherViewModel).FullName, preview.ViewModelName);
        _ = Assert.IsType<FixtureOtherViewModel>(preview.View!.DataContext);
        Assert.Equal(typeof(FixtureOtherViewModel).FullName, preview.ViewModels[Path.GetFullPath(first)]);
    }

    [AvaloniaFact]
    public void IncludeChange_OfAChildControl_RendersTheChangedStaticResource()
    {
        using TempDir view = new();
        string file = view.Write("Views/Main.axaml", """
            <Decorator xmlns="https://github.com/avaloniaui">
              <Border>
                <Border.Resources>
                  <ResourceDictionary>
                    <ResourceDictionary.MergedDictionaries>
                      <ResourceInclude Source="/Styles/Texts.axaml" />
                    </ResourceDictionary.MergedDictionaries>
                  </ResourceDictionary>
                </Border.Resources>
                <TextBlock Text="{StaticResource Text}" />
              </Border>
            </Decorator>
            """);
        string texts = view.Write("Styles/Texts.axaml", TextResources("Before"));
        using ProjectPreview preview = Create(Options(view, file));
        File.WriteAllText(texts, TextResources("First"));
        preview.Show(file);

        File.WriteAllText(texts, TextResources("Second"));

        Assert.True(WaitForChange(preview));
        Assert.Equal("Second", Assert.IsType<TextBlock>(Assert.IsType<Border>(Assert.IsType<Decorator>(preview.View).Child).Child).Text);
    }

    [AvaloniaFact]
    public void IncludeChange_ToABrokenFile_GivesTheIncludeErrorInError()
    {
        using TempDir view = new();
        string file = view.Write("Views/Main.axaml", """
            <TextBlock xmlns="https://github.com/avaloniaui">
              <TextBlock.Resources>
                <ResourceDictionary>
                  <ResourceDictionary.MergedDictionaries>
                    <ResourceInclude Source="/Styles/Texts.axaml" />
                  </ResourceDictionary.MergedDictionaries>
                </ResourceDictionary>
              </TextBlock.Resources>
            </TextBlock>
            """);
        string texts = view.Write("Styles/Texts.axaml", TextResources("Before"));
        using ProjectPreview preview = Create(Options(view, file));
        File.WriteAllText(texts, TextResources("First"));
        preview.Show(file);

        File.WriteAllText(texts, "<ResourceDictionary");

        Assert.True(WaitForChange(preview));
        Assert.Contains($"{Path.Combine("Styles", "Texts.axaml")}: ", preview.Error, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public void AppFileChange_ToABrokenFile_GivesTheErrorInStylesError()
    {
        using TempDir view = new();
        string file = view.Write("Views/Main.axaml", TextBlockXaml);
        string app = view.Write("App.axaml", """<Application xmlns="https://github.com/avaloniaui" />""");
        ProjectSet projects = ProjectSet.Load(Options(view, file));
        AppStyles appStyles = new(AppStylesCopy.None, () => AppStylesCopy.None, projects.CreateRenderers(DesignServices.None));
        _ = appStyles.CreateCopy();
        using ProjectPreview preview = new(Options(view, file), projects, DesignServices.None, appStyles, new Dictionary<string, string>());
        preview.Show(file);

        File.WriteAllText(app, "<Application");

        Assert.True(WaitForChange(preview));
        Assert.Contains("App.axaml", preview.StylesError, StringComparison.Ordinal);
        Assert.Null(preview.Error);
    }

    private static string TextResources(string text) => $"""
        <ResourceDictionary xmlns="https://github.com/avaloniaui" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
          <x:String x:Key="Text">{text}</x:String>
        </ResourceDictionary>
        """;

    private static ProjectPreview Create(HostOptions options)
    {
        ProjectSet projects = ProjectSet.Load(options);
        AppStyles appStyles = new(AppStylesCopy.None, () => AppStylesCopy.None, projects.CreateRenderers(DesignServices.None));
        return new ProjectPreview(options, projects, DesignServices.None, appStyles, new Dictionary<string, string>());
    }

    private static HostOptions Options(TempDir view, string file, params TempDir[] referenced) =>
        new(file, view.Path, ViewAssembly, null, "Loader.dll", null, Path.Combine(view.Path, "hand-off.json"))
        {
            ReferencedProjects = referenced.Length == 0 ? null : string.Join(Path.PathSeparator, referenced.Select(r => r.Path)),
        };

    // Run the dispatcher loop until the preview requests a stop, or until the timeout.
    private static HandOff? WaitForStop(ProjectPreview preview)
    {
        HandOff? request = null;
        DispatcherFrame frame = new();
        void OnStopRequested(object? sender, HandOff e)
        {
            request = e;
            frame.Continue = false;
        }

        preview.StopRequested += OnStopRequested;
        using (DispatcherTimer.RunOnce(() => frame.Continue = false, stopTimeout))
        {
            Dispatcher.UIThread.PushFrame(frame);
        }

        preview.StopRequested -= OnStopRequested;
        return request;
    }

    // Run the dispatcher loop until the preview changes, or until the timeout. True when the preview changed.
    private static bool WaitForChange(ProjectPreview preview)
    {
        bool isChanged = false;
        DispatcherFrame frame = new();
        void OnChanged(object? sender, EventArgs e)
        {
            isChanged = true;
            frame.Continue = false;
        }

        preview.Changed += OnChanged;
        using (DispatcherTimer.RunOnce(() => frame.Continue = false, stopTimeout))
        {
            Dispatcher.UIThread.PushFrame(frame);
        }

        preview.Changed -= OnChanged;
        return isChanged;
    }
}
