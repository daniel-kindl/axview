namespace AxView.Resolution;

/// <summary>The launcher cannot prepare a preview. The message tells the user what to fix.</summary>
/// <param name="message">The message.</param>
/// <param name="projectWithoutApp">The project of the view, when no built desktop app contains its assembly. Otherwise null.</param>
internal sealed class PreviewSetupException(string message, string? projectWithoutApp = null) : Exception(message)
{
    /// <summary>Gets the project of the view, when no built desktop app contains its assembly. Null for any other cause.</summary>
    public string? ProjectWithoutApp { get; } = projectWithoutApp;
}
