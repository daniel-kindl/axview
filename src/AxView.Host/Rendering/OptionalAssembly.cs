using System.Reflection;

namespace AxView.Host.Rendering;

/// <summary>Loads an assembly that the target app can ship or not.</summary>
internal static class OptionalAssembly
{
    /// <summary>Loads the assembly.</summary>
    /// <param name="name">The name of the assembly.</param>
    /// <returns>The assembly, or null when the output of the target app does not contain it.</returns>
    public static Assembly? Load(AssemblyName name)
    {
        try
        {
            return Assembly.Load(name);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }

    /// <inheritdoc cref="Load(AssemblyName)" />
    public static Assembly? Load(string name) => Load(new AssemblyName(name));
}
