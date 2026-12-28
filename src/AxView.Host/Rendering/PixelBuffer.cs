using System.Runtime.InteropServices;

using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace AxView.Host.Rendering;

/// <summary>The pixels of a PNG file. Each pixel has four bytes.</summary>
/// <remarks>All files that one host loads have the same order of the color channels, but the order depends on the operating system.</remarks>
/// <param name="size">The size of the picture.</param>
/// <param name="bytes">The pixels, row by row. For <see cref="Save"/>, the order of the bytes is blue, green, red, and alpha.</param>
internal sealed class PixelBuffer(PixelSize size, byte[] bytes)
{
    /// <summary>The number of bytes of one pixel.</summary>
    public const int BytesPerPixel = 4;

    private const int ColorChannels = 3;
    private const double ScreenDpi = 96;

    private readonly byte[] bytes = bytes;

    /// <summary>Gets the size of the picture.</summary>
    public PixelSize Size { get; } = size;

    /// <summary>Reads the pixels of a file.</summary>
    /// <remarks>A tool that makes PNG files smaller can save a gray picture with one byte for each pixel.</remarks>
    /// <exception cref="InvalidDataException">The file is not a picture that Avalonia can read, or the user cannot read it.</exception>
    public static PixelBuffer Load(string path)
    {
        try
        {
            using FileStream stream = File.OpenRead(path);
            using WriteableBitmap bitmap = WriteableBitmap.Decode(stream);
            using ILockedFramebuffer frame = bitmap.Lock();
            int rowLength = frame.RowBytes;
            byte[] bytes = new byte[rowLength * frame.Size.Height];
            Marshal.Copy(frame.Address, bytes, 0, bytes.Length);
            int width = frame.Size.Width;
            return rowLength switch
            {
                _ when rowLength == width * BytesPerPixel => new PixelBuffer(frame.Size, bytes),
                _ when rowLength == width => new PixelBuffer(frame.Size, [.. bytes.SelectMany(gray => new[] { gray, gray, gray, byte.MaxValue })]),
                _ => throw new InvalidDataException($"The picture '{path}' has a color format that AxView cannot compare."),
            };
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or NullReferenceException or IOException or UnauthorizedAccessException)
        {
            // Skia has no error of its own for a bad file. The type of the exception depends on the Avalonia version.
            string reason = ex is IOException or UnauthorizedAccessException ? "cannot be read" : "is not a picture";
            throw new InvalidDataException($"The file '{path}' {reason}.", ex);
        }
    }

    /// <summary>Writes a PNG file without transparency.</summary>
    public void Save(string path)
    {
        using WriteableBitmap bitmap = new(Size, new Vector(ScreenDpi, ScreenDpi), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        using (ILockedFramebuffer frame = bitmap.Lock())
        {
            int rowLength = Size.Width * BytesPerPixel;
            for (int row = 0; row < Size.Height; row++)
            {
                Marshal.Copy(bytes, row * rowLength, IntPtr.Add(frame.Address, row * frame.RowBytes), rowLength);
            }
        }

        bitmap.Save(path);
    }

    /// <summary>Tells if a pixel is the same in the other picture. A pixel that only one of them has is different.</summary>
    /// <param name="other">The other picture.</param>
    /// <param name="column">The column of the pixel.</param>
    /// <param name="row">The row of the pixel.</param>
    /// <param name="tolerance">The largest difference of a color channel that still counts as the same.</param>
    public bool IsSame(PixelBuffer other, int column, int row, int tolerance)
    {
        if (!Contains(column, row) || !other.Contains(column, row))
        {
            return false;
        }

        int index = IndexOf(column, row);
        int otherIndex = other.IndexOf(column, row);
        for (int channel = 0; channel < BytesPerPixel; channel++)
        {
            if (Math.Abs(bytes[index + channel] - other.bytes[otherIndex + channel]) > tolerance)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gives the mean of the color channels of a pixel. A pixel outside the picture is white.</summary>
    /// <param name="column">The column of the pixel.</param>
    /// <param name="row">The row of the pixel.</param>
    public byte GetBrightness(int column, int row)
    {
        if (!Contains(column, row))
        {
            return byte.MaxValue;
        }

        int index = IndexOf(column, row);
        return (byte)((bytes[index] + bytes[index + 1] + bytes[index + 2]) / ColorChannels);
    }

    private bool Contains(int column, int row) => column < Size.Width && row < Size.Height;

    private int IndexOf(int column, int row) => ((row * Size.Width) + column) * BytesPerPixel;
}
