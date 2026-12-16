namespace RandoliX.Core.Abstractions.Diagnostics;

public sealed class DiagnosticBag
{
    private readonly List<Diagnostic> _items = [];

    public IReadOnlyList<Diagnostic> Items => _items;

    public bool HasErrors => _items.Exists(static d => d.Severity == DiagnosticSeverity.Error);

    public void Add(Diagnostic diagnostic) => _items.Add(diagnostic);

    public void Error(
        string code,
        string message,
        SourceLocation? location = null,
        DiagnosticCategory category = DiagnosticCategory.User)
        => _items.Add(new Diagnostic(DiagnosticSeverity.Error, category, code, message, location));

    public void Warning(
        string code,
        string message,
        SourceLocation? location = null,
        DiagnosticCategory category = DiagnosticCategory.User)
        => _items.Add(new Diagnostic(DiagnosticSeverity.Warning, category, code, message, location));
}
