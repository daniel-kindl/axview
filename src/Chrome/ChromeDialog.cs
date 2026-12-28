using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace AxView.Chrome;

/// <summary>A small dialog in the AxView look: the content, and a row with a Close button. The launcher and the preview window use it.</summary>
internal abstract class ChromeDialog : Window
{
    // Wide enough for the title bar buttons and the full title.
    private const double MinimumWidth = 360;

    /// <summary>Makes an empty dialog.</summary>
    /// <param name="title">The title of the window.</param>
    protected ChromeDialog(string title)
    {
        Title = title;
        Icon = AppIcon.Get();
        SizeToContent = SizeToContent.WidthAndHeight;
        CanResize = false;
        ShowInTaskbar = false;
        MinWidth = MinimumWidth;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Resources.MergedDictionaries.Add(ChromeStyle.CreateResources());
        ChromeStyle.SetBrush(this, BackgroundProperty, ChromeStyle.WindowBrushKey);
    }

    /// <summary>Shows the dialog over a window, in the light or dark variant of that window.</summary>
    /// <param name="owner">The window. It takes no input until the dialog closes.</param>
    /// <returns>A task that ends when the dialog closes.</returns>
    public Task ShowOver(Window owner)
    {
        RequestedThemeVariant = owner.RequestedThemeVariant;
        return ShowDialog(owner);
    }

    /// <summary>Puts the content in the dialog.</summary>
    /// <param name="body">The content above the buttons.</param>
    /// <param name="actions">The buttons at the left of the button row.</param>
    protected void SetBody(Control body, params Control[] actions)
    {
        Button close = new() { Content = "Close", IsCancel = true, IsDefault = true, Margin = new Thickness(ChromeStyle.SpacingExtraLarge, 0, 0, 0) };
        close.Click += (_, _) => Close();
        DockPanel.SetDock(close, Dock.Right);
        StackPanel left = new() { Orientation = Orientation.Horizontal, Spacing = ChromeStyle.SpacingMedium };
        left.Children.AddRange(actions);
        StackPanel content = new()
        {
            Margin = new Thickness(ChromeStyle.SpacingExtraLarge),
            Spacing = ChromeStyle.SpacingExtraLarge,
            Children = { body, new DockPanel { Children = { close, left } } },
        };
        ChromeControlStyles.Apply(content);
        Content = content;
    }
}
