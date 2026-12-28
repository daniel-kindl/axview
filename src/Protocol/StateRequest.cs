namespace AxView.Protocol;

/// <summary>Selects the element of a snapshot that gets a state.</summary>
/// <remarks>The argument form is <c>State:Element</c>, for example <c>PointerOver:btnSave</c>.</remarks>
/// <param name="State">The state of the element.</param>
/// <param name="Element">The <c>x:Name</c> of the element, or its text, for example the text of a button.</param>
internal sealed record StateRequest(ElementState State, string Element)
{
    private const char Separator = ':';

    /// <summary>Reads the argument form. The name of the state can have any case.</summary>
    /// <exception cref="ArgumentException">The text has no known state or no element.</exception>
    public static StateRequest Parse(string text)
    {
        int separator = text.IndexOf(Separator, StringComparison.Ordinal);
        return separator < 0
            ? throw new ArgumentException($"The state '{text}' is not in the form State:Element.")
            : Create(text[..separator], text[(separator + 1)..]);
    }

    /// <summary>Makes a request from the name of a state and an element. The name of the state can have any case.</summary>
    /// <exception cref="ArgumentException">The state is not known, or the element is empty.</exception>
    public static StateRequest Create(string state, string element)
    {
        // Enum.TryParse also accepts numbers. Thus compare with the names.
        string[] names = Enum.GetNames<ElementState>();
        string name = names.FirstOrDefault(name => string.Equals(name, state, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException($"The state '{state}' is not one of: {string.Join(", ", names)}.");
        return string.IsNullOrWhiteSpace(element)
            ? throw new ArgumentException($"The state '{name}' needs an element.")
            : new StateRequest(Enum.Parse<ElementState>(name), element);
    }

    /// <summary>Gives the argument form.</summary>
    public string ToArgument() => $"{State}{Separator}{Element}";
}
