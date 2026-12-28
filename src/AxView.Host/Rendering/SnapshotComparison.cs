using System.Globalization;

using Avalonia;

namespace AxView.Host.Rendering;

/// <summary>Compares the PNG of a snapshot with a saved picture, pixel by pixel.</summary>
/// <remarks>
/// A difference also writes a picture next to the PNG of the snapshot. For example, <c>main.png</c> gives <c>main.diff.png</c>.
/// It shows the changed pixels in red, on a faint gray copy of the snapshot.
/// </remarks>
internal static class SnapshotComparison
{
    private const string PictureExtension = ".diff.png";

    // The graphics card can round a color in a different way.
    private const int ColorTolerance = 2;

    // The gray copy keeps only this part of the contrast, so that the red pixels are easy to find.
    private const int FaintDivisor = 4;

    /// <summary>Compares two PNG files. Deletes the difference picture of an earlier run.</summary>
    /// <param name="savedPng">The saved picture.</param>
    /// <param name="png">The new snapshot.</param>
    /// <returns>The difference, or null when both look the same. A saved picture that is missing or not readable is a difference.</returns>
    public static SnapshotDifference? Compare(string savedPng, string png)
    {
        string picture = Path.ChangeExtension(png, PictureExtension);
        File.Delete(picture);
        if (!File.Exists(savedPng))
        {
            return new SnapshotDifference(savedPng, null, $"There is no saved picture '{savedPng}'.");
        }

        PixelBuffer saved;
        try
        {
            saved = PixelBuffer.Load(savedPng);
        }
        catch (InvalidDataException ex)
        {
            return new SnapshotDifference(savedPng, null, ex.Message);
        }

        return Compare(saved, PixelBuffer.Load(png), picture) is string message ? new SnapshotDifference(savedPng, picture, message) : null;
    }

    // Writes the difference picture and gives the message, or null when both look the same.
    private static string? Compare(PixelBuffer saved, PixelBuffer current, string picture)
    {
        PixelSize size = new(Math.Max(saved.Size.Width, current.Size.Width), Math.Max(saved.Size.Height, current.Size.Height));
        byte[] pixels = new byte[size.Width * size.Height * PixelBuffer.BytesPerPixel];
        int changed = 0;
        (int left, int top, int right, int bottom) = (size.Width, size.Height, 0, 0);
        for (int row = 0; row < size.Height; row++)
        {
            for (int column = 0; column < size.Width; column++)
            {
                Span<byte> pixel = pixels.AsSpan(((row * size.Width) + column) * PixelBuffer.BytesPerPixel, PixelBuffer.BytesPerPixel);
                if (saved.IsSame(current, column, row, ColorTolerance))
                {
                    byte gray = (byte)(byte.MaxValue - ((byte.MaxValue - current.GetBrightness(column, row)) / FaintDivisor));
                    ((ReadOnlySpan<byte>)[gray, gray, gray, byte.MaxValue]).CopyTo(pixel);
                    continue;
                }

                // The order of the bytes is blue, green, red, and alpha.
                ((ReadOnlySpan<byte>)[0, 0, byte.MaxValue, byte.MaxValue]).CopyTo(pixel);
                changed++;
                (left, top) = (Math.Min(left, column), Math.Min(top, row));
                (right, bottom) = (Math.Max(right, column + 1), Math.Max(bottom, row + 1));
            }
        }

        if (changed == 0)
        {
            return null;
        }

        new PixelBuffer(size, pixels).Save(picture);
        string sizes = saved.Size == current.Size
            ? string.Empty
            : $"The size is {TextOf(current.Size)}, and the saved picture has {TextOf(saved.Size)}. ";
        string place = string.Create(CultureInfo.InvariantCulture, $"{left},{top} {right - left}x{bottom - top}");
        return string.Create(CultureInfo.InvariantCulture, $"{sizes}{changed} of {size.Width * size.Height} pixels are different, in {place}.");
    }

    private static string TextOf(PixelSize size) => string.Create(CultureInfo.InvariantCulture, $"{size.Width}x{size.Height}");
}
