using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

using AxView.Chrome;

namespace AxView.Picker;

/// <summary>One row of the recent file list: a file icon, the file name above its folder, and the day.</summary>
/// <remarks>The tooltip shows the full path.</remarks>
internal sealed class RecentFileItem : DockPanel
{
    private const double RowHeight = 44;

    /// <summary>Creates the row for one file.</summary>
    /// <param name="file">The file.</param>
    /// <param name="today">The current day.</param>
    public RecentFileItem(RecentFile file, DateTime today)
    {
        Height = RowHeight;
        Margin = new Thickness(ChromeStyle.SpacingMedium, 0);
        Background = Brushes.Transparent;
        PathIcon icon = ChromeControls.CreateIcon(ChromeIcon.View);
        icon.Margin = new Thickness(0, 0, ChromeStyle.SpacingMedium, 0);
        icon.VerticalAlignment = VerticalAlignment.Center;
        ChromeStyle.SetBrush(icon, PathIcon.ForegroundProperty, ChromeStyle.MutedTextBrushKey);

        // The end of the folder path is the part that tells files apart.
        TextBlock folder = new()
        {
            Text = ShortFolder(file.Path),
            FontSize = ChromeStyle.FontSizeNormal,
            TextTrimming = TextTrimming.LeadingCharacterEllipsis,
        };
        ChromeStyle.SetBrush(folder, TextBlock.ForegroundProperty, ChromeStyle.MutedTextBrushKey);
        TextBlock name = new() { Text = Path.GetFileNameWithoutExtension(file.Path), TextTrimming = TextTrimming.CharacterEllipsis };
        Children.Add(icon);
        if (file.Opened is DateOnly opened)
        {
            TextBlock day = new()
            {
                Text = FormatDay(opened, DateOnly.FromDateTime(today)),
                FontSize = ChromeStyle.FontSizeNormal,
                Margin = new Thickness(ChromeStyle.SpacingLarge, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };
            ChromeStyle.SetBrush(day, TextBlock.ForegroundProperty, ChromeStyle.MutedTextBrushKey);
            SetDock(day, Dock.Right);
            Children.Add(day);
        }

        Children.Add(new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center, Children = { name, folder } });
        ToolTip.SetTip(this, file.Path);
    }

    /// <summary>Gives a day as a short text, for example <c>Today</c>, <c>12 Dec</c>, or <c>3 Nov 2025</c>.</summary>
    /// <param name="day">The day.</param>
    /// <param name="today">The current day.</param>
    public static string FormatDay(DateOnly day, DateOnly today) =>
        (today.DayNumber - day.DayNumber) switch
        {
            0 => "Today",
            1 => "Yesterday",
            _ => day.ToString(day.Year == today.Year ? "d MMM" : "d MMM yyyy", CultureInfo.InvariantCulture),
        };

    // A path in the home folder starts with ~, as in a terminal. Windows does not use that.
    private static string? ShortFolder(string path)
    {
        string? folder = Path.GetDirectoryName(path);
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return !OperatingSystem.IsWindows() && home.Length > 1 && folder?.StartsWith(home + Path.DirectorySeparatorChar, StringComparison.Ordinal) == true
            ? $"~{folder[home.Length..]}"
            : folder;
    }
}
