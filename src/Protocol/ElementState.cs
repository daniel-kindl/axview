namespace AxView.Protocol;

/// <summary>A state that a snapshot gives to one element without real input.</summary>
internal enum ElementState
{
    /// <summary>The pointer is over the element.</summary>
    PointerOver,

    /// <summary>The pointer presses the element.</summary>
    Pressed,

    /// <summary>The element has the keyboard focus.</summary>
    Focused,

    /// <summary>The element is disabled.</summary>
    Disabled,

    /// <summary>The element has a data validation error.</summary>
    Error,
}
