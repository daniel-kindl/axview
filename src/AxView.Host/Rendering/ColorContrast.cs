using Avalonia.Media;

namespace AxView.Host.Rendering;

/// <summary>Calculates with colors as WCAG 2.2 defines it.</summary>
internal static class ColorContrast
{
    private const double RedWeight = 0.2126;
    private const double GreenWeight = 0.7152;
    private const double BlueWeight = 0.0722;
    private const double FlareLuminance = 0.05;

    // The two parts of the sRGB transfer function.
    private const double LinearLimit = 0.04045;
    private const double LinearDivisor = 12.92;
    private const double CurveOffset = 0.055;
    private const double CurveExponent = 2.4;

    /// <summary>Gives the contrast ratio of two opaque colors, from 1 to 21.</summary>
    public static double Ratio(Color first, Color second)
    {
        double firstLuminance = Luminance(first);
        double secondLuminance = Luminance(second);
        double lighter = Math.Max(firstLuminance, secondLuminance);
        double darker = Math.Min(firstLuminance, secondLuminance);
        return (lighter + FlareLuminance) / (darker + FlareLuminance);
    }

    /// <summary>Paints a color on an opaque color.</summary>
    /// <param name="top">The color to paint. Its alpha is the opacity.</param>
    /// <param name="bottom">The opaque color below it.</param>
    public static Color Blend(Color top, Color bottom)
    {
        double opacity = (double)top.A / byte.MaxValue;
        byte Mix(byte over, byte under) => (byte)Math.Round((over * opacity) + (under * (1 - opacity)));
        return Color.FromRgb(Mix(top.R, bottom.R), Mix(top.G, bottom.G), Mix(top.B, bottom.B));
    }

    /// <summary>Multiplies the alpha of a color with an opacity.</summary>
    public static Color Fade(Color color, double opacity) =>
        Color.FromArgb((byte)Math.Round(color.A * Math.Clamp(opacity, 0, 1)), color.R, color.G, color.B);

    private static double Luminance(Color color) =>
        (RedWeight * Linear(color.R)) + (GreenWeight * Linear(color.G)) + (BlueWeight * Linear(color.B));

    private static double Linear(byte channel)
    {
        double value = (double)channel / byte.MaxValue;
        return value <= LinearLimit ? value / LinearDivisor : Math.Pow((value + CurveOffset) / (1 + CurveOffset), CurveExponent);
    }
}
