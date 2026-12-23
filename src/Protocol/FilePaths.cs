namespace AxView.Protocol;

/// <summary>The rule of the operating system for upper and lower case in file paths.</summary>
internal static class FilePaths
{
    /// <summary>Gets the comparison of two paths.</summary>
    public static StringComparison Comparison { get; } =
        OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

    /// <summary>Gets the comparer for a collection of paths.</summary>
    public static StringComparer Comparer { get; } = StringComparer.FromComparison(Comparison);
}
