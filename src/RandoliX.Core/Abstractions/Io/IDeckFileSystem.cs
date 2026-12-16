namespace RandoliX.Core.Abstractions.Io;

public interface IDeckFileSystem
{
    bool FileExists(string path);

    string ReadAllText(string path);

    string GetFullPath(string path);
}
