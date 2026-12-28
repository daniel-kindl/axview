using System.ComponentModel;
using System.Diagnostics;

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

using AxView.Protocol;

namespace AxView.Chrome;

/// <summary>The panel at the right with the settings that have no control in the toolbar, and with the facts about AxView.</summary>
/// <remarks>
/// The launcher and the preview window use it. Each change applies at once. The window saves the values.
/// Each row has its label at the left and its control at the right.
/// </remarks>
internal sealed class SettingsPanel : Border
{
    private const double PanelWidth = 300;
    private const double HeaderHeight = 40;
    private const double RowHeight = 40;
    private const double LogoSize = 32;

    private static readonly Uri website = new("https://daniel-kindl.github.io/axview/");
    private static readonly Uri source = new("https://github.com/daniel-kindl/axview");

    // The default variant of the AxView window is the variant of the system.
    private readonly RadioButton systemTheme = ChromeControls.CreateChoice("System");
    private readonly RadioButton lightTheme = ChromeControls.CreateChoice("Light");
    private readonly RadioButton darkTheme = ChromeControls.CreateChoice("Dark");
    private readonly ToggleButton runAppStartup = ChromeControls.CreateSwitch();
    private readonly ToggleButton setDesignMode = ChromeControls.CreateSwitch();
    private bool isShowing;

    /// <summary>Creates a hidden panel.</summary>
    /// <param name="info">The facts about AxView.</param>
    public SettingsPanel(AboutInfo info)
    {
        IsVisible = false;
        Width = PanelWidth;
        BorderThickness = new Thickness(1, 0, 0, 0);
        ChromeControlStyles.Apply(this);
        ChromeStyle.SetBrush(this, BackgroundProperty, ChromeStyle.WindowBrushKey);
        ChromeStyle.SetBrush(this, BorderBrushProperty, ChromeStyle.BorderBrushKey);
        ToolTip.SetTip(runAppStartup, nameof(Application.OnFrameworkInitializationCompleted));
        foreach (ToggleButton button in new[] { systemTheme, lightTheme, darkTheme, runAppStartup, setDesignMode })
        {
            button.IsCheckedChanged += (_, _) => OnChanged(button);
        }

        StackPanel rows = new()
        {
            Margin = new Thickness(ChromeStyle.SpacingLarge, 0, ChromeStyle.SpacingLarge, ChromeStyle.SpacingLarge),
            Children =
            {
                CreateSectionTitle("Window", ChromeStyle.SpacingSmall),
                CreateRow("Theme", CreateSegments(systemTheme, lightTheme, darkTheme)),
                CreateSectionTitle("App in the preview"),
                CreateRow("Run startup code", runAppStartup),
                CreateRow("Design.IsDesignMode", setDesignMode),
                CreateSectionTitle("About"),
                CreateProduct(info),
                CreateRow("Avalonia", CreateMutedText(info.AvaloniaVersion)),
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(-ChromeControls.IconButtonPadding, ChromeStyle.SpacingSmall, 0, 0),
                    Children = { CreateLink("Website", website), CreateLink("GitHub", source) },
                },
            },
        };
        Child = new DockPanel { Children = { CreateHeader(), new ScrollViewer { Content = rows } } };
    }

    /// <summary>Occurs after the user changed a value. The argument puts only that value in other settings.</summary>
    /// <remarks>Another window can save the other values at any time. Thus the window must not write the values that the panel shows.</remarks>
    public event EventHandler<Func<Settings, Settings>>? Changed;

    /// <summary>Gets the theme of the AxView window that the panel shows.</summary>
    public PreviewTheme WindowTheme { get; private set; }

    /// <summary>Shows the values of the settings in the panel. This is not a change of the user.</summary>
    /// <param name="settings">The settings.</param>
    public void Show(Settings settings)
    {
        isShowing = true;
        lightTheme.IsChecked = settings.WindowTheme == PreviewTheme.Light;
        darkTheme.IsChecked = settings.WindowTheme == PreviewTheme.Dark;
        systemTheme.IsChecked = settings.WindowTheme == PreviewTheme.Default;
        runAppStartup.IsChecked = settings.RunAppStartup;
        setDesignMode.IsChecked = settings.SetDesignMode;
        isShowing = false;
    }

    // A choice of another theme clears the old choice after this event. Thus only the new choice gives the theme.
    private void OnChanged(ToggleButton button)
    {
        if (button is RadioButton)
        {
            if (button.IsChecked != true)
            {
                return;
            }

            WindowTheme = button == lightTheme ? PreviewTheme.Light : button == darkTheme ? PreviewTheme.Dark : PreviewTheme.Default;
        }

        if (!isShowing)
        {
            Changed?.Invoke(this, settings => AddTo(settings, button));
        }
    }

    private Settings AddTo(Settings settings, ToggleButton changed)
    {
        bool isOn = changed.IsChecked == true;
        return changed == runAppStartup ? settings with { RunAppStartup = isOn }
            : changed == setDesignMode ? settings with { SetDesignMode = isOn }
            : settings with { WindowTheme = WindowTheme };
    }

    private DockPanel CreateHeader()
    {
        Button close = ChromeControls.CreateIconButton(ChromeIcon.Close, "Close the settings");
        close.Click += (_, _) => IsVisible = false;
        DockPanel.SetDock(close, Dock.Right);
        DockPanel header = new()
        {
            Height = HeaderHeight,
            Margin = new Thickness(ChromeStyle.SpacingLarge, 0, ChromeStyle.SpacingSmall, 0),
            Children =
            {
                close,
                new TextBlock { Text = "Settings", FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center },
            },
        };
        DockPanel.SetDock(header, Dock.Top);
        return header;
    }

    private static TextBlock CreateSectionTitle(string text, double spaceAbove = ChromeStyle.SpacingExtraLarge)
    {
        TextBlock title = CreateMutedText(text);
        title.FontSize = ChromeStyle.FontSizeNormal;
        title.FontWeight = FontWeight.SemiBold;
        title.Margin = new Thickness(0, spaceAbove, 0, 0);
        return title;
    }

    private static TextBlock CreateMutedText(string text)
    {
        TextBlock block = new() { Text = text, VerticalAlignment = VerticalAlignment.Center };
        ChromeStyle.SetBrush(block, TextBlock.ForegroundProperty, ChromeStyle.MutedTextBrushKey);
        return block;
    }

    private static Border CreateRow(string label, Control value)
    {
        AutomationProperties.SetName(value, label);
        value.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(value, Dock.Right);
        Border row = new()
        {
            MinHeight = RowHeight,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = new DockPanel { Children = { value, new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center } } },
        };
        ChromeStyle.SetBrush(row, BorderBrushProperty, ChromeStyle.BorderBrushKey);
        return row;
    }

    private static Border CreateSegments(params RadioButton[] choices)
    {
        StackPanel items = new() { Orientation = Orientation.Horizontal };
        items.Children.AddRange(choices);
        Border segments = new()
        {
            Padding = new Thickness(ChromeStyle.SpacingExtraSmall),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(ChromeStyle.CornerRadius),
            Child = items,
        };
        ChromeStyle.SetBrush(segments, BackgroundProperty, ChromeStyle.FieldBrushKey);
        ChromeStyle.SetBrush(segments, BorderBrushProperty, ChromeStyle.BorderBrushKey);
        return segments;
    }

    private static StackPanel CreateProduct(AboutInfo info)
    {
        TextBlock date = CreateMutedText($"{info.BuildDate:yyyy-MM-dd}");
        date.FontSize = ChromeStyle.FontSizeNormal;
        return new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = ChromeStyle.SpacingMedium,
            Margin = new Thickness(0, ChromeStyle.SpacingMedium, 0, ChromeStyle.SpacingSmall),
            Children =
            {
                AppIcon.CreateFace(LogoSize),
                new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    Children = { new TextBlock { Text = $"AxView {info.Version}", FontWeight = FontWeight.SemiBold }, date },
                },
            },
        };
    }

    private static Button CreateLink(string text, Uri uri)
    {
        TextBlock label = new() { Text = text };
        ChromeStyle.SetBrush(label, TextBlock.ForegroundProperty, ChromeStyle.AccentBrushKey);
        Button link = ChromeControls.CreateFlatButton(label);
        ToolTip.SetTip(link, uri.AbsoluteUri);
        link.Click += (_, _) => Open(uri);
        return link;
    }

    // Avalonia 11.0 has no launcher for links.
    private static void Open(Uri uri)
    {
        try
        {
            using Process? browser = Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Win32Exception ex)
        {
            Console.Error.WriteLine($"axview: cannot open {uri}: {ex.Message}");
        }
    }
}
