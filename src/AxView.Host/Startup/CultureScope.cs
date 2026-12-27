using System.Globalization;

namespace AxView.Host.Startup;

/// <summary>Gives the code of the target app a culture. <see cref="Dispose"/> gives the previous cultures back.</summary>
internal sealed class CultureScope : IDisposable
{
    private readonly bool isSet;
    private readonly CultureInfo culture = CultureInfo.CurrentCulture;
    private readonly CultureInfo uiCulture = CultureInfo.CurrentUICulture;
    private readonly CultureInfo? defaultCulture = CultureInfo.DefaultThreadCurrentCulture;
    private readonly CultureInfo? defaultUICulture = CultureInfo.DefaultThreadCurrentUICulture;

    /// <summary>Sets the culture of the formats and of the resources.</summary>
    /// <param name="name">The name of the culture, for example <c>cs-CZ</c>. Null keeps the cultures.</param>
    public CultureScope(string? name)
    {
        isSet = name is not null;
        if (name is not null)
        {
            Set(CultureInfo.GetCultureInfo(name), CultureInfo.GetCultureInfo(name));

            // The dispatcher jobs and the other threads of the app do not get the culture of this call.
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture;
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (!isSet)
        {
            return;
        }

        Set(culture, uiCulture);
        CultureInfo.DefaultThreadCurrentCulture = defaultCulture;
        CultureInfo.DefaultThreadCurrentUICulture = defaultUICulture;
    }

    private static void Set(CultureInfo culture, CultureInfo uiCulture)
    {
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = uiCulture;
    }
}
