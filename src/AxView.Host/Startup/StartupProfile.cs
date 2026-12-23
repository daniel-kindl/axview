using System.Runtime;

namespace AxView.Host.Startup;

/// <summary>Makes the next start of the host faster with the multicore JIT of .NET.</summary>
/// <remarks>
/// The Avalonia assemblies and the XAML loader have no native code. Thus the JIT compiles them at each start.
/// The runtime records the compiled methods in a profile file. At the next start, it compiles them on other threads before their first use.
/// The runtime ignores the entries of an assembly that changed.
/// </remarks>
internal static class StartupProfile
{
    /// <summary>The name of the profile file in the folder.</summary>
    public const string FileName = "axview-host.jitprofile";

    /// <summary>Plays the profile of the last start, and records a new one.</summary>
    /// <param name="directory">The folder of the profile file. It must exist. Null records nothing.</param>
    public static void Start(string? directory)
    {
        if (directory is null)
        {
            return;
        }

        ProfileOptimization.SetProfileRoot(directory);
        ProfileOptimization.StartProfile(FileName);
    }
}
