using System.Text;
using RandoliX.Core.Abstractions.Io;

namespace RandoliX.Console.Io;

public sealed class FileDeckFileSystem : IDeckFileSystem
{
    public bool FileExists(string path) => File.Exists(path);

    public string ReadAllText(string path) => File.ReadAllText(path, Encoding.UTF8);

    public string GetFullPath(string path) => Path.GetFullPath(path);
}
