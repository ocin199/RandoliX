using RandoliX.Core.Abstractions.Diagnostics;
using RandoliX.Core.Abstractions.Io;
using RandoliX.Core.Slices.ParseControlDeck.Syntax;

namespace RandoliX.Core.Slices.ParseControlDeck;

public sealed record ParseControlDeckInput(
    string ControlDeckPath,
    IDeckFileSystem FileSystem);

public sealed record ParseControlDeckOutput(
    ControlDeckDocument Document,
    IReadOnlyList<Diagnostic> Diagnostics)
{
    public bool HasErrors => Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error);
}

public static class ParseControlDeckHandler
{
    public static ParseControlDeckOutput Handle(
        ParseControlDeckInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.FileSystem);

        var diagnostics = new DiagnosticBag();
        string fullPath;

        try
        {
            fullPath = input.FileSystem.GetFullPath(input.ControlDeckPath);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            diagnostics.Error(
                "RX0001",
                $"Invalid control deck path '{input.ControlDeckPath}': {ex.Message}",
                category: DiagnosticCategory.Io);
            return new ParseControlDeckOutput(
                new ControlDeckDocument(input.ControlDeckPath, []),
                diagnostics.Items);
        }

        string text;
        try
        {
            text = input.FileSystem.ReadAllText(fullPath);
        }
        catch (FileNotFoundException)
        {
            diagnostics.Error(
                "RX0004",
                $"Control deck file not found: '{fullPath}'.",
                category: DiagnosticCategory.Io);
            return new ParseControlDeckOutput(new ControlDeckDocument(fullPath, []), diagnostics.Items);
        }
        catch (DirectoryNotFoundException)
        {
            diagnostics.Error(
                "RX0004",
                $"Directory for control deck not found: '{fullPath}'.",
                category: DiagnosticCategory.Io);
            return new ParseControlDeckOutput(new ControlDeckDocument(fullPath, []), diagnostics.Items);
        }
        catch (UnauthorizedAccessException ex)
        {
            diagnostics.Error(
                "RX0006",
                $"Access denied reading control deck '{fullPath}': {ex.Message}",
                category: DiagnosticCategory.Io);
            return new ParseControlDeckOutput(new ControlDeckDocument(fullPath, []), diagnostics.Items);
        }
        catch (IOException ex)
        {
            diagnostics.Error(
                "RX0005",
                $"Cannot read control deck '{fullPath}': {ex.Message}",
                category: DiagnosticCategory.Io);
            return new ParseControlDeckOutput(new ControlDeckDocument(fullPath, []), diagnostics.Items);
        }

        cancellationToken.ThrowIfCancellationRequested();

        var lines = ControlDeckLexer.Lex(text, fullPath, diagnostics);
        var document = ControlDeckParser.Parse(fullPath, lines, diagnostics);
        return new ParseControlDeckOutput(document, diagnostics.Items);
    }
}
