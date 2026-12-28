extern alias host;

using System.Runtime.CompilerServices;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;

using AxView.Tests.Fixtures;

using host::AxView.Host.Rendering;

namespace AxView.Tests.Host;

public sealed class ViewPositionTests
{
    private const string AvaloniaXmlns = "xmlns=\"https://github.com/avaloniaui\"";

    private const string List =
        """<ListBox Height="100"><Border Height="400" /><Border Height="400" /><Border Height="400" /></ListBox>""";

    private const string Scroller = """<ScrollViewer Height="100"><Border Height="1000" /></ScrollViewer>""";

    [AvaloniaFact]
    public void Reload_KeepsTheTabAndTheScrollOffsetThatTheUserSelected()
    {
        using TempDir dir = new();
        using LivePreview preview = new(Renderer(dir));
        Window window = Show(preview, dir.Write("Main.axaml", Tabs("<Border />", Scroller)));
        TabsOf(window).SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();
        ScrollerOf(window).Offset = new Vector(0, 300);

        Save(preview, dir, Tabs("<TextBlock />", $"<StackPanel>{Scroller}</StackPanel>"));

        Assert.Equal(1, TabsOf(window).SelectedIndex);
        Assert.Equal(300, ScrollerOf(window).Offset.Y);
        window.Close();
    }

    // Each reload makes a new view. The place must not get lost after the first one.
    [AvaloniaFact]
    public void Reload_MoreThanOnce_KeepsTheTab()
    {
        using TempDir dir = new();
        using LivePreview preview = new(Renderer(dir));
        Window window = Show(preview, dir.Write("Main.axaml", Tabs("<Border />", "<Border />")));
        TabsOf(window).SelectedIndex = 1;

        Save(preview, dir, Tabs("<Border />", "<TextBlock />"));
        Save(preview, dir, "<TabControl");
        Save(preview, dir, Tabs("<TextBlock />", "<TextBlock />"));

        Assert.Equal(1, TabsOf(window).SelectedIndex);
        window.Close();
    }

    // The second load comes before the layout of the first one.
    [AvaloniaFact]
    public void Reload_TwoTimesBeforeTheLayout_KeepsTheTab()
    {
        using TempDir dir = new();
        using LivePreview preview = new(Renderer(dir));
        Window window = Show(preview, dir.Write("Main.axaml", Tabs("<Border />", "<Border />")));
        TabsOf(window).SelectedIndex = 1;

        preview.Reload();
        preview.Reload();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(1, TabsOf(window).SelectedIndex);
        window.Close();
    }

    // The user changes the file to see another tab. The old tab of the preview must not win.
    [AvaloniaFact]
    public void Reload_TabThatTheUserDidNotSelect_FollowsTheFile()
    {
        using TempDir dir = new();
        using LivePreview preview = new(Renderer(dir));
        Window window = Show(preview, dir.Write("Main.axaml", Tabs("<Border />", "<Border />")));

        Save(preview, dir, Tabs("<Border />", "<Border />").Replace("<TabControl", "<TabControl SelectedIndex=\"1\"", StringComparison.Ordinal));

        Assert.Equal(1, TabsOf(window).SelectedIndex);
        window.Close();
    }

    [AvaloniaFact]
    public void Reload_FileWithoutTheSelectedTab_ShowsTheFirstTab()
    {
        using TempDir dir = new();
        using LivePreview preview = new(Renderer(dir));
        Window window = Show(preview, dir.Write("Main.axaml", Tabs("<Border />", "<Border />", "<Border />")));
        TabsOf(window).SelectedIndex = 2;

        Save(preview, dir, Tabs("<Border />", "<Border />"));

        Assert.Equal(0, TabsOf(window).SelectedIndex);
        Assert.Null(preview.Error);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(Scroller, 0, 1)]
    [InlineData(List, 1, 0)]
    public void Reload_ScrolledContentInAnotherTab_KeepsItsOffset(string content, int scrolledTab, int openTab)
    {
        using TempDir dir = new();
        using LivePreview preview = new(Renderer(dir));
        string[] contents = ["<Border />", "<Border />"];
        contents[scrolledTab] = content;
        Window window = Show(preview, dir.Write("Main.axaml", Tabs(contents)));
        Select(window, scrolledTab);
        LastScrollerOf(window).Offset = new Vector(0, 300);
        Dispatcher.UIThread.RunJobs();
        Select(window, openTab);

        // The offset must also stay when the user does not open the tab between two saves.
        Save(preview, dir, Tabs(contents));
        Save(preview, dir, Tabs(contents));
        Select(window, scrolledTab);

        Assert.Equal(300, LastScrollerOf(window).Offset.Y);
        Assert.Null(preview.Error);
        window.Close();
    }

    // Each text box has a scroll viewer too. While the user scrolls, the list makes more of them.
    [AvaloniaFact]
    public void Reload_ScrolledListOfTextBoxes_KeepsItsOffset()
    {
        string list = $"<ListBox {AvaloniaXmlns} Height=\"100\">{string.Concat(Enumerable.Repeat("<TextBox Height=\"40\" />", 60))}</ListBox>";
        using TempDir dir = new();
        using LivePreview preview = new(Renderer(dir));
        Window window = Show(preview, dir.Write("Main.axaml", list));
        for (int offset = 0; offset <= 1000; offset += 50)
        {
            ListScrollerOf(window).Offset = new Vector(0, offset);
            Dispatcher.UIThread.RunJobs();
        }

        Save(preview, dir, list);

        Assert.InRange(ListScrollerOf(window).Offset.Y, 900, 1100);
        window.Close();
    }

    // The inner tab control does not exist before the user opens the outer tab.
    [AvaloniaFact]
    public void Reload_TabControlOfATemplateInAnotherTab_KeepsItsTab()
    {
        const string Inner = """
            <ContentControl Content="Page">
              <ContentControl.ContentTemplate>
                <DataTemplate>
                  <TabControl Name="tabInner"><TabItem Header="A" /><TabItem Header="B" /></TabControl>
                </DataTemplate>
              </ContentControl.ContentTemplate>
            </ContentControl>
            """;
        using TempDir dir = new();
        using LivePreview preview = new(Renderer(dir));
        Window window = Show(preview, dir.Write("Main.axaml", Tabs("<Border />", Inner)));
        Select(window, 1);
        window.GetVisualDescendants().OfType<TabControl>().Last().SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();

        Save(preview, dir, Tabs("<Border />", Inner));

        Assert.Equal([1, 1], window.GetVisualDescendants().OfType<TabControl>().Select(tab => tab.SelectedIndex));
        window.Close();
    }

    [AvaloniaFact]
    public void Reload_UserScrolledToTheTop_StaysAtTheTop()
    {
        string scrolled = $"<ScrollViewer {AvaloniaXmlns} Offset=\"0,300\"><Border Height=\"1000\" /></ScrollViewer>";
        using TempDir dir = new();
        using LivePreview preview = new(Renderer(dir));
        Window window = Show(preview, dir.Write("Main.axaml", scrolled));
        double first = ScrollerOf(window).Offset.Y;
        ScrollerOf(window).Offset = default;

        Save(preview, dir, scrolled);

        Assert.Equal(300, first);
        Assert.Equal(0, ScrollerOf(window).Offset.Y);
        window.Close();
    }

    // For example, a list that shows after its items are loaded.
    [AvaloniaFact]
    public void Reload_ListThatShowsLate_KeepsItsOffset()
    {
        string list = List.Replace("<ListBox", $"<ListBox {AvaloniaXmlns} IsVisible=\"False\"", StringComparison.Ordinal);
        using TempDir dir = new();
        using LivePreview preview = new(Renderer(dir));
        Window window = Show(preview, dir.Write("Main.axaml", list));
        Assert.IsType<ListBox>(preview.View).IsVisible = true;
        Dispatcher.UIThread.RunJobs();
        ListScrollerOf(window).Offset = new Vector(0, 300);

        Save(preview, dir, list.Replace("IsVisible=\"False\"", string.Empty, StringComparison.Ordinal));

        Assert.Equal(300, ListScrollerOf(window).Offset.Y);
        window.Close();
    }

    // For example, a ViewModel that loads its tabs. The tab control then selects the first one. The user did not select it.
    [AvaloniaFact]
    public void Reload_TabsThatCameLate_FollowTheFile()
    {
        using TempDir dir = new();
        using LivePreview preview = new(Renderer(dir));
        Window window = Show(preview, dir.Write("Main.axaml", Tabs()));
        _ = TabsOf(window).Items.Add(new TabItem());
        _ = TabsOf(window).Items.Add(new TabItem());
        TabsOf(window).SelectedIndex = 0;

        Save(preview, dir, Tabs("<Border />", "<Border />").Replace("<TabControl", "<TabControl SelectedIndex=\"1\"", StringComparison.Ordinal));

        Assert.Equal(1, TabsOf(window).SelectedIndex);
        window.Close();
    }

    // Both tabs have a scroll viewer. The offset belongs to the one that the file does not have any more.
    [AvaloniaFact]
    public void Reload_FileWithoutTheScrolledTab_DoesNotScrollAnotherTab()
    {
        using TempDir dir = new();
        using LivePreview preview = new(Renderer(dir));
        Window window = Show(preview, dir.Write("Main.axaml", Tabs(Scroller, Scroller)));
        Select(window, 1);
        ScrollerOf(window).Offset = new Vector(0, 300);

        Save(preview, dir, Tabs(Scroller));

        Assert.Equal(0, ScrollerOf(window).Offset.Y);
        Assert.Null(preview.Error);
        window.Close();
    }

    [AvaloniaFact]
    public void Reload_TabStrip_KeepsTheTab()
    {
        const string Strip = $"<TabStrip {AvaloniaXmlns}><TabStripItem Content=\"A\" /><TabStripItem Content=\"B\" /></TabStrip>";
        using TempDir dir = new();
        using LivePreview preview = new(Renderer(dir));
        Window window = Show(preview, dir.Write("Main.axaml", Strip));
        Assert.IsType<TabStrip>(preview.View).SelectedIndex = 1;

        Save(preview, dir, Strip);

        Assert.Equal(1, Assert.IsType<TabStrip>(preview.View).SelectedIndex);
        window.Close();
    }

    // A user can save the file hundreds of times. The old views must not stay in the memory.
    [AvaloniaFact]
    public void Reload_ReleasesTheOldViews()
    {
        using TempDir dir = new();
        using LivePreview preview = new(Renderer(dir));
        Window window = Show(preview, dir.Write("Main.axaml", Tabs("<Border />", "<Border />")));
        WeakReference oldView = ReferTo(preview);

        for (int i = 0; i < 3; i++)
        {
            Save(preview, dir, Tabs("<Border />", "<Border />"));
        }

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(oldView.IsAlive);
        window.Close();
    }

    // The tab control with the name moved in the file.
    [AvaloniaFact]
    public void Reload_NamedControl_FindsItAtItsNewPlace()
    {
        const string Named = """<TabControl Name="tabMain"><TabItem Header="A" /><TabItem Header="B" /></TabControl>""";
        const string Other = """<TabControl><TabItem Header="A" /><TabItem Header="B" /></TabControl>""";
        using TempDir dir = new();
        using LivePreview preview = new(Renderer(dir));
        Window window = Show(preview, dir.Write("Main.axaml", $"<StackPanel {AvaloniaXmlns}>{Named}</StackPanel>"));
        TabsOf(window).SelectedIndex = 1;

        Save(preview, dir, $"<StackPanel {AvaloniaXmlns}>{Other}{Named}</StackPanel>");

        TabControl[] controls = [.. window.GetVisualDescendants().OfType<TabControl>()];
        Assert.Equal([0, 1], controls.Select(control => control.SelectedIndex));
        window.Close();
    }

    [AvaloniaFact]
    public void Show_TheFileAgain_StartsAtTheFirstTab()
    {
        using TempDir dir = new();
        using LivePreview preview = new(Renderer(dir));
        string file = dir.Write("Main.axaml", Tabs("<Border />", "<Border />"));
        Window window = Show(preview, file);
        TabsOf(window).SelectedIndex = 1;

        preview.Show(file);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, TabsOf(window).SelectedIndex);
        window.Close();
    }

    private static string Tabs(params string[] contents) =>
        $"<TabControl {AvaloniaXmlns}>{string.Concat(contents.Select(content => $"<TabItem Header=\"Tab\">{content}</TabItem>"))}</TabControl>";

    private static Window Show(LivePreview preview, string file)
    {
        Window window = new() { Width = 500, Height = 400, Styles = { new FluentTheme() } };
        preview.Changed += (_, _) => window.Content = preview.View;
        preview.Show(file);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static void Save(LivePreview preview, TempDir dir, string xaml)
    {
        _ = dir.Write("Main.axaml", xaml);
        preview.Reload();
        Dispatcher.UIThread.RunJobs();
    }

    private static TabControl TabsOf(Window window) => window.GetVisualDescendants().OfType<TabControl>().First();

    // A debug build keeps the values of a method until its end. Thus the test must not read the view itself.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ReferTo(LivePreview preview) => new(preview.View);

    private static void Select(Window window, int tab)
    {
        TabsOf(window).SelectedIndex = tab;
        Dispatcher.UIThread.RunJobs();
    }

    private static ScrollViewer ListScrollerOf(Window window) =>
        window.GetVisualDescendants().OfType<ScrollViewer>().First(viewer => viewer.TemplatedParent is ListBox);

    // The scroll viewer of the tab content. A window has no other one.
    private static ScrollViewer LastScrollerOf(Window window) => window.GetVisualDescendants().OfType<ScrollViewer>().Last();

    private static ScrollViewer ScrollerOf(Window window) =>
        window.GetVisualDescendants().OfType<ScrollViewer>().First(viewer => viewer.Content is Border);

    private static PreviewRenderer Renderer(TempDir dir) => new(typeof(ViewPositionTests).Assembly, dir.Path, DesignServices.None);
}
