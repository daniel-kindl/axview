using System.Reflection;

namespace AxView.Host.Rendering;

/// <summary>Gives the types that the XAML of a project can use.</summary>
/// <remarks>
/// These are all types of the local assembly and the exported types of the assemblies that it references.
/// A reference that does not load is skipped. A type that does not load is skipped.
/// </remarks>
internal static class ProjectTypes
{
    /// <summary>Loads the local assembly and its references, and gives the types of each.</summary>
    /// <param name="localAssembly">The assembly that the project builds.</param>
    /// <returns>One item for each assembly. The local assembly is first.</returns>
    public static IEnumerable<(Assembly Assembly, IReadOnlyList<Type> Types)> List(Assembly localAssembly)
    {
        yield return (localAssembly, ListOwn(localAssembly));
        foreach (AssemblyName reference in localAssembly.GetReferencedAssemblies())
        {
            Assembly? assembly = OptionalAssembly.Load(reference);
            if (assembly is not null)
            {
                yield return (assembly, SafeTypes(assembly.GetExportedTypes));
            }
        }
    }

    /// <summary>Gives all types of the assembly, also the types that are not public.</summary>
    /// <param name="assembly">The assembly of a project.</param>
    public static IReadOnlyList<Type> ListOwn(Assembly assembly) => SafeTypes(assembly.GetTypes);

    private static Type[] SafeTypes(Func<Type[]> getTypes)
    {
        try
        {
            return getTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return [.. ex.Types.OfType<Type>()];
        }
    }
}
