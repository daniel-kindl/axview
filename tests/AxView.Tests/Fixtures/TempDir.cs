using AxView.Resolution;

namespace AxView.Tests.Fixtures;

internal sealed class TempDir : IDisposable
{
    public TempDir()
    {
        string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "axview-tests", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(path);

        // The temporary folder of macOS is behind a link, and AxView gives paths without links.
        Path = PhysicalFolder.Resolve(path);
    }

    public string Path { get; }

    public string Write(string relativePath, string content = "")
    {
        string full = System.IO.Path.Combine(Path, relativePath.Replace('/', System.IO.Path.DirectorySeparatorChar));
        _ = Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
        return full;
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
        }
    }
}
