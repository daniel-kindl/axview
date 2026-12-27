namespace AxView.Protocol;

/// <summary>One of the looks that a run saves, when the user gives more than one size or theme.</summary>
/// <remarks>The text form is the name, for example <c>Phone-Dark</c>, <c>500x300</c>, or <c>Light</c>. A list has commas.</remarks>
/// <param name="Size">The size of the snapshots, or null when the user gives none.</param>
/// <param name="Theme">The theme variant of the snapshots, or null when the user gives none.</param>
internal sealed record SnapshotVariant(PreviewSize? Size, PreviewTheme? Theme)
{
    private const char ListSeparator = ',';
    private const char PartSeparator = '-';

    /// <summary>Gets the name. It is a part of the file names of the run.</summary>
    public string Name => string.Join(PartSeparator, new[] { Size?.ToArgument(), Theme?.ToString() }.OfType<string>());

    /// <summary>Gives each combination of the sizes and the themes. Without them, it gives one variant with no size and no theme.</summary>
    /// <param name="sizes">The sizes with commas between them, or null.</param>
    /// <param name="themes">The theme variants with commas between them, or null.</param>
    /// <exception cref="ArgumentException">A value is not a size or a theme, or it occurs more than once.</exception>
    public static IReadOnlyList<SnapshotVariant> Combine(string? sizes, string? themes)
    {
        IReadOnlyList<PreviewSize?> sizeList = sizes is null ? [null] : [.. sizes.Split(ListSeparator).Select(PreviewSize.Parse)];
        IReadOnlyList<PreviewTheme?> themeList =
            themes is null ? [null] : [.. themes.Split(ListSeparator).Select(text => (PreviewTheme?)HostOptions.ParseTheme(text))];
        SnapshotVariant[] variants = [.. sizeList.SelectMany(size => themeList.Select(theme => new SnapshotVariant(size, theme)))];
        string? twice = variants.GroupBy(variant => variant.Name).FirstOrDefault(group => group.Skip(1).Any())?.Key;
        return twice is null ? variants : throw new ArgumentException($"The snapshot variant '{twice}' occurs more than once.");
    }

    /// <summary>Writes the text form of a list.</summary>
    public static string ToArgument(IEnumerable<SnapshotVariant> variants) =>
        string.Join(ListSeparator, variants.Select(variant => variant.Name));

    /// <summary>Reads the text form of a list.</summary>
    /// <exception cref="ArgumentException">A part of the text is not a size or a theme.</exception>
    public static IReadOnlyList<SnapshotVariant> Parse(string text) => [.. text.Split(ListSeparator).Select(ParseName)];

    /// <summary>Gives the path of a file of this variant. For example, <c>main.png</c> gives <c>main.Phone-Dark.png</c>.</summary>
    /// <param name="path">The path that the user gives.</param>
    public string PathOf(string path) => Path.ChangeExtension(path, Name + Path.GetExtension(path));

    private static SnapshotVariant ParseName(string name)
    {
        string[] parts = name.Split(PartSeparator);
        string last = parts[^1];
        bool hasTheme = Enum.GetNames<PreviewTheme>().Contains(last, StringComparer.OrdinalIgnoreCase);
        string size = string.Join(PartSeparator, hasTheme ? parts[..^1] : parts);
        return new SnapshotVariant(
            hasTheme && (size.Length == 0) ? null : PreviewSize.Parse(size),
            hasTheme ? HostOptions.ParseTheme(last) : null);
    }
}
