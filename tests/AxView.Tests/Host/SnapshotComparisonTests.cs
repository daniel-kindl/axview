extern alias host;

using System.Runtime.InteropServices;

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

using AxView.Tests.Fixtures;

using host::AxView.Host.Rendering;

namespace AxView.Tests.Host;

public sealed class SnapshotComparisonTests
{
    // 4x2 white pixels.
    private const string GrayWhitePicture =
        "iVBORw0KGgoAAAANSUhEUgAAAAQAAAACCAAAAABawyK/AAAAEklEQVQI12P8z8DAwMTAwMAAAAkVAQP3PVBhAAAAAElFTkSuQmCC";

    private const int White = unchecked((int)0xFFFFFFFF);
    private const int Black = unchecked((int)0xFF000000);
    private const int Red = unchecked((int)0xFFFF0000);

    [AvaloniaFact]
    public void Compare_SamePixels_GivesNullAndDeletesTheOldPicture()
    {
        using TempDir dir = new();
        string saved = Save(dir, "saved.png", new PixelSize(8, 4), White);
        string png = Save(dir, "main.png", new PixelSize(8, 4), White);
        string oldPicture = dir.Write("main.diff.png");

        Assert.Null(SnapshotComparison.Compare(saved, png));
        Assert.False(File.Exists(oldPicture));
    }

    [AvaloniaFact]
    public void Compare_ChangedPixels_CountsThemAndMarksThemRed()
    {
        using TempDir dir = new();
        string saved = Save(dir, "saved.png", new PixelSize(8, 4), White);
        string png = Save(dir, "main.png", new PixelSize(8, 4), White, (2, 1, Black), (5, 3, Black));

        SnapshotDifference? difference = SnapshotComparison.Compare(saved, png);

        Assert.NotNull(difference);
        Assert.Equal("2 of 32 pixels are different, in 2,1 4x3.", difference.Message);
        Assert.Equal(saved, difference.SavedFile);
        Assert.Equal(Path.Combine(dir.Path, "main.diff.png"), difference.Picture);
        int[] picture = Load(difference.Picture!);
        Assert.Equal([10, 29], Enumerable.Range(0, picture.Length).Where(index => picture[index] == Red));
    }

    // The graphics cards of two computers can round a color in a different way.
    [AvaloniaTheory]
    [InlineData(0xFD, true)]
    [InlineData(0xFC, false)]
    public void Compare_AlmostTheSameColor_AllowsTheRoundingOfAGraphicsCard(int blue, bool isSame)
    {
        using TempDir dir = new();
        string saved = Save(dir, "saved.png", new PixelSize(2, 2), White);
        string png = Save(dir, "main.png", new PixelSize(2, 2), White, (0, 0, (White & ~0xFF) | blue));

        Assert.Equal(isSame, SnapshotComparison.Compare(saved, png) is null);
    }

    [AvaloniaTheory]
    [InlineData(4, 4, 8, 4, "The size is 8x4, and the saved picture has 4x4. 16 of 32 pixels are different, in 4,0 4x4.")]
    [InlineData(8, 4, 4, 4, "The size is 4x4, and the saved picture has 8x4. 16 of 32 pixels are different, in 4,0 4x4.")]
    [InlineData(4, 2, 2, 4, "The size is 2x4, and the saved picture has 4x2. 12 of 16 pixels are different, in 0,0 4x4.")]
    public void Compare_OtherSize_GivesBothSizes(int savedWidth, int savedHeight, int width, int height, string message)
    {
        using TempDir dir = new();
        string saved = Save(dir, "saved.png", new PixelSize(savedWidth, savedHeight), White);
        string png = Save(dir, "main.png", new PixelSize(width, height), White);

        Assert.Equal(message, SnapshotComparison.Compare(saved, png)?.Message);
    }

    [AvaloniaFact]
    public void Compare_NoSavedPicture_TellsItAndWritesNoPicture()
    {
        using TempDir dir = new();
        string png = Save(dir, "main.png", new PixelSize(2, 2), White);

        SnapshotDifference? difference = SnapshotComparison.Compare(Path.Combine(dir.Path, "none", "main.png"), png);

        Assert.Contains("There is no saved picture", difference?.Message, StringComparison.Ordinal);
        Assert.Null(difference?.Picture);
        Assert.False(File.Exists(Path.Combine(dir.Path, "main.diff.png")));
    }

    // For example, the text pointer of a file in Git LFS, or an empty file.
    [AvaloniaTheory]
    [InlineData("version https://git-lfs.github.com/spec/v1")]
    [InlineData("")]
    public void Compare_SavedFileThatIsNoPicture_TellsIt(string content)
    {
        using TempDir dir = new();
        string saved = dir.Write("saved.png", content);
        string png = Save(dir, "main.png", new PixelSize(2, 2), White);

        Assert.Contains("is not a picture", SnapshotComparison.Compare(saved, png)?.Message, StringComparison.Ordinal);
    }

    // Tools that make PNG files smaller save a gray picture with one byte for each pixel.
    [AvaloniaFact]
    public void Compare_SavedPictureInGrayFormat_ComparesTheColors()
    {
        using TempDir dir = new();
        string saved = Path.Combine(dir.Path, "saved.png");
        File.WriteAllBytes(saved, Convert.FromBase64String(GrayWhitePicture));
        string same = Save(dir, "same.png", new PixelSize(4, 2), White);
        string changed = Save(dir, "changed.png", new PixelSize(4, 2), White, (3, 1, Black));

        Assert.Null(SnapshotComparison.Compare(saved, same));
        Assert.Equal("1 of 8 pixels are different, in 3,1 1x1.", SnapshotComparison.Compare(saved, changed)?.Message);
    }

    // Another program can lock the file. One such file must not stop a run of all files.
    [AvaloniaFact]
    public void Compare_SavedPictureThatCannotBeRead_TellsIt()
    {
        using TempDir dir = new();
        string png = Save(dir, "main.png", new PixelSize(2, 2), White);
        string saved = Save(dir, "saved.png", new PixelSize(2, 2), White);
        using FileStream locked = new(saved, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        Assert.Contains("cannot be read", SnapshotComparison.Compare(saved, png)?.Message, StringComparison.Ordinal);
    }

    private static string Save(TempDir dir, string name, PixelSize size, int color, params (int Column, int Row, int Color)[] others)
    {
        int[] pixels = [.. Enumerable.Repeat(color, size.Width * size.Height)];
        foreach ((int column, int row, int other) in others)
        {
            pixels[(row * size.Width) + column] = other;
        }

        string path = Path.Combine(dir.Path, name);
        new PixelBuffer(size, MemoryMarshal.AsBytes(pixels.AsSpan()).ToArray()).Save(path);
        return path;
    }

    // Gives the pixels as alpha, red, green, and blue.
    private static int[] Load(string path)
    {
        using FileStream stream = File.OpenRead(path);
        using WriteableBitmap bitmap = WriteableBitmap.Decode(stream);
        using ILockedFramebuffer frame = bitmap.Lock();
        int[] pixels = new int[frame.Size.Width * frame.Size.Height];
        for (int row = 0; row < frame.Size.Height; row++)
        {
            Marshal.Copy(IntPtr.Add(frame.Address, row * frame.RowBytes), pixels, row * frame.Size.Width, frame.Size.Width);
        }

        return frame.Format == PixelFormat.Bgra8888 ? pixels : [.. pixels.Select(SwapRedAndBlue)];
    }

    private static int SwapRedAndBlue(int color) => (color & unchecked((int)0xFF00FF00)) | ((color & 0xFF) << 16) | ((color >> 16) & 0xFF);
}
