namespace AxView.Protocol;

/// <summary>One of the looks that a run saves, when the user gives more than one size, theme, or culture.</summary>
/// <remarks>
/// The text form has the size, the theme, and the culture, for example <c>Phone-Dark/cs-CZ</c>, <c>500x300</c>, <c>Light</c>, or <c>/cs-CZ</c>.
/// A list has commas.
/// </remarks>
/// <param name="Size">The size of the snapshots, or null when the user gives none.</param>
/// <param name="Theme">The theme variant of the snapshots, or null when the user gives none.</param>
/// <param name="Culture">The name of the culture of the app, or null when the user gives none.</param>
internal sealed record SnapshotVariant(PreviewSize? Size, PreviewTheme? Theme, string? Culture = null)
{
    private const char ListSeparator = ',';
    private const char PartSeparator = '-';
    private const char CultureSeparator = '/';

    /// <summary>Gets the name, for example <c>Phone-Dark-cs-CZ</c>. It is a part of the file names of the run.</summary>
    public string Name => string.Join(PartSeparator, new[] { Look, Culture }.Where(part => !string.IsNullOrEmpty(part)));

    private string Look => string.Join(PartSeparator, new[] { Size?.ToArgument(), Theme?.ToString() }.OfType<string>());

    /// <summary>Gives each combination of the sizes, the themes, and the cultures. Without them, it gives one variant with no values.</summary>
    /// <param name="sizes">The sizes with commas between them, or null.</param>
    /// <param name="themes">The theme variants with commas between them, or null.</param>
    /// <param name="cultures">The culture names with commas between them, or null.</param>
    /// <exception cref="ArgumentException">A value is not a size, a theme, or a culture, or it occurs more than once.</exception>
    public static IReadOnlyList<SnapshotVariant> Combine(string? sizes, string? themes, string? cultures)
    {
        IReadOnlyList<PreviewSize?> sizeList = sizes is null ? [null] : [.. sizes.Split(ListSeparator).Select(PreviewSize.Parse)];
        IReadOnlyList<PreviewTheme?> themeList =
            themes is null ? [null] : [.. themes.Split(ListSeparator).Select(text => (PreviewTheme?)HostOptions.ParseTheme(text))];
        IReadOnlyList<string?> cultureList = cultures is null ? [null] : [.. cultures.Split(ListSeparator).Select(HostOptions.ParseCulture)];
        SnapshotVariant[] variants =
        [
            .. from size in sizeList
               from theme in themeList
               from culture in cultureList
               select new SnapshotVariant(size, theme, culture),
        ];
        string? twice = variants.GroupBy(variant => variant.Name).FirstOrDefault(group => group.Skip(1).Any())?.Key;
        return twice is null ? variants : throw new ArgumentException($"The snapshot variant '{twice}' occurs more than once.");
    }

    /// <summary>Writes the text form of a list.</summary>
    public static string ToArgument(IEnumerable<SnapshotVariant> variants) =>
        string.Join(ListSeparator, variants.Select(variant => variant.Culture is null ? variant.Look : $"{variant.Look}{CultureSeparator}{variant.Culture}"));

    /// <summary>Reads the text form of a list.</summary>
    /// <exception cref="ArgumentException">A part of the text is not a size, a theme, or a culture.</exception>
    public static IReadOnlyList<SnapshotVariant> Parse(string text) => [.. text.Split(ListSeparator).Select(ParseVariant)];

    /// <summary>Gives the path of a file of this variant. For example, <c>main.png</c> gives <c>main.Phone-Dark.png</c>.</summary>
    /// <param name="path">The path that the user gives.</param>
    public string PathOf(string path) => Path.ChangeExtension(path, Name + Path.GetExtension(path));

    private static SnapshotVariant ParseVariant(string text)
    {
        string[] halves = text.Split(CultureSeparator, 2);
        string? culture = halves.Length == 1 ? null : HostOptions.ParseCulture(halves[1]);
        return halves[0].Length == 0 && culture is not null ? new SnapshotVariant(null, null, culture) : ParseLook(halves[0]) with { Culture = culture };
    }

    private static SnapshotVariant ParseLook(string text)
    {
        string[] parts = text.Split(PartSeparator);
        string last = parts[^1];
        bool hasTheme = Enum.GetNames<PreviewTheme>().Contains(last, StringComparer.OrdinalIgnoreCase);
        string size = string.Join(PartSeparator, hasTheme ? parts[..^1] : parts);
        return new SnapshotVariant(
            hasTheme && (size.Length == 0) ? null : PreviewSize.Parse(size),
            hasTheme ? HostOptions.ParseTheme(last) : null);
    }
}
