using RandoliX.Core.Abstractions.Io;

namespace RandoliX.Core.Test.TestInfrastructure;

internal sealed class InMemoryDeckFileSystem : IDeckFileSystem
{
    private readonly Dictionary<string, string> _files = new(StringComparer.Ordinal);
    private readonly string _root;

    public InMemoryDeckFileSystem(string? root = null)
    {
        _root = root ?? Path.Combine(Path.GetTempPath(), "randolix-tests");
    }

    public string Root => _root;

    public string Add(string path, string content)
    {
        var fullPath = GetFullPath(path);
        _files[fullPath] = content;
        return fullPath;
    }

    public bool FileExists(string path) => _files.ContainsKey(GetFullPath(path));

    public string ReadAllText(string path)
    {
        var fullPath = GetFullPath(path);
        if (!_files.TryGetValue(fullPath, out var content))
        {
            throw new FileNotFoundException($"File '{fullPath}' was not found.", fullPath);
        }

        return content;
    }

    public string GetFullPath(string path) => Path.GetFullPath(path, _root);
}
