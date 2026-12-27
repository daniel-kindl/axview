using System.Resources;

namespace Sample.App;

/// <summary>The texts of the app in English, Czech, and Arabic.</summary>
public static class Texts
{
    private static readonly ResourceManager resources = new(typeof(Texts));

    public static string Welcome => resources.GetString(nameof(Welcome)) ?? nameof(Welcome);

    public static decimal Price => 1234.5m;
}
