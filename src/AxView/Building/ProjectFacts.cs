namespace AxView.Building;

/// <summary>The facts of a library project that a shell app needs.</summary>
/// <param name="TargetFramework">The framework of the shell app, for example <c>net10.0</c>.</param>
/// <param name="AvaloniaVersion">The Avalonia version that the project resolves, for example <c>12.2.1</c>.</param>
internal sealed record ProjectFacts(string TargetFramework, string AvaloniaVersion);
