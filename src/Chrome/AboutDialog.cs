using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AxView.Chrome;

/// <summary>A dialog that shows the version, the build date, and the Avalonia version. The launcher and the preview window use it.</summary>
internal sealed class AboutDialog : ChromeDialog
{
    private const double HeaderIconSize = 48;
    private const double LabelWidth = 100;

    private static readonly Uri website = new("https://daniel-kindl.github.io/axview/");
    private static readonly Uri source = new("https://github.com/daniel-kindl/axview");

    /// <summary>Makes the dialog.</summary>
    /// <param name="info">The facts to show.</param>
    public AboutDialog(AboutInfo info)
        : base("About AxView")
    {
        StackPanel header = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = ChromeStyle.SpacingLarge,
            Children =
            {
                AppIcon.CreateFace(HeaderIconSize),
                new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new TextBlock { Text = "AxView", FontSize = ChromeStyle.FontSizeTitle, FontWeight = FontWeight.SemiBold },
                        CreateMutedText($"Version {info.Version}"),
                    },
                },
            },
        };

        SetBody(
            new StackPanel
            {
                Spacing = ChromeStyle.SpacingLarge,
                Children =
                {
                    header,
                    new StackPanel
                    {
                        Spacing = ChromeStyle.SpacingSmall,
                        Children =
                        {
                            CreateRow("Avalonia", info.AvaloniaVersion),
                            CreateRow("Build date", string.Create(CultureInfo.InvariantCulture, $"{info.BuildDate:yyyy-MM-dd}")),
                        },
                    },
                },
            },
            CreateLink("Website", website),
            CreateLink("GitHub", source));
    }

    private static TextBlock CreateMutedText(string text)
    {
        TextBlock block = new() { Text = text };
        ChromeStyle.SetBrush(block, TextBlock.ForegroundProperty, ChromeStyle.MutedTextBrushKey);
        return block;
    }

    private static StackPanel CreateRow(string label, string value)
    {
        TextBlock name = CreateMutedText(label);
        name.Width = LabelWidth;
        return new StackPanel { Orientation = Orientation.Horizontal, Children = { name, new SelectableTextBlock { Text = value } } };
    }

    private static Button CreateLink(string text, Uri uri)
    {
        Button button = new() { Content = text };
        ToolTip.SetTip(button, uri.AbsoluteUri);
        button.Click += (_, _) => Open(uri);
        return button;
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
