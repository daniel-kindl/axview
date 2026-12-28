using AxView.Resolution;

namespace AxView.Building;

/// <summary>Reads the <see cref="ProjectFacts"/> of a project.</summary>
internal interface IProjectFactsReader
{
    /// <summary>Restores the project and reads its facts.</summary>
    /// <param name="projectPath">The project file.</param>
    /// <param name="cancellation">Stops the restore.</param>
    /// <exception cref="PreviewSetupException">The restore failed or was canceled, or no desktop app can use the project.</exception>
    Task<ProjectFacts> ReadAsync(string projectPath, CancellationToken cancellation);
}
