extern alias host;

using System.Reflection;

namespace AxView.Tests.Host;

/// <summary>Checks the Avalonia version that the host build compiles against.</summary>
/// <remarks>
/// The host runs on the Avalonia assemblies of the target app.
/// A reference to a newer minor version fails in an app on an older minor version of the same major version.
/// ADR 0002 requires the first release of each major version.
/// </remarks>
public sealed class AvaloniaReferenceTests
{
    [Fact]
    public void HostBuild_ReferencesTheFirstReleaseOfItsAvaloniaMajorVersion()
    {
        AssemblyName[] avaloniaReferences =
        [
            .. typeof(host::AxView.Host.PreviewApp).Assembly
                .GetReferencedAssemblies()
                .Where(reference => reference.Name?.StartsWith("Avalonia", StringComparison.Ordinal) == true),
        ];

        Assert.NotEmpty(avaloniaReferences);
        Assert.All(avaloniaReferences, reference => Assert.Equal(new Version(reference.Version!.Major, 0, 0, 0), reference.Version));
    }
}
