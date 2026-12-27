using System.Globalization;

using Avalonia.Controls;

namespace AxView.Tests.Fixtures;

/// <summary>A text with the cultures of a thread that does not get the cultures of its creator.</summary>
public sealed class ThreadCultureText : TextBlock
{
    /// <summary>Reads the cultures.</summary>
    public ThreadCultureText()
    {
        string cultures = string.Empty;
        Thread thread = new(() => cultures = $"{CultureInfo.CurrentUICulture.Name} {CultureInfo.CurrentCulture.Name}");
        thread.UnsafeStart();
        thread.Join();
        Text = cultures;
    }
}
