using System.Text;

namespace CRC3D3.CustomScripts.Tests;

/// <summary>Temp root folder for one test, deleted at dispose.</summary>
public abstract class TempRoot : IDisposable
{
    protected TempRoot()
    {
        Root = Directory.CreateTempSubdirectory("customscripts-").FullName;
    }

    protected string Root { get; }

    public void Dispose()
    {
        if (Directory.Exists(Root))
        {
            Directory.Delete(Root, true);
        }

        GC.SuppressFinalize(this);
    }

    /// <summary>Writes file below root, folders created.</summary>
    /// <param name="relativePath">Path with <c>/</c> separators.</param>
    /// <param name="text">Content, UTF-8 without BOM.</param>
    protected string Write(string relativePath, string text) => WriteBytes(relativePath, Encoding.UTF8.GetBytes(text));

    protected string WriteBytes(string relativePath, byte[] data)
    {
        string path = Path.Combine(Root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, data);
        return path;
    }
}
