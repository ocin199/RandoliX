namespace RandoliX.Core.Abstractions.Diagnostics;

public enum DiagnosticSeverity
{
    Warning,
    Error,
}

public enum DiagnosticCategory
{
    User,
    Io,
    Environment,
    Internal,
}

public sealed record Diagnostic(
    DiagnosticSeverity Severity,
    DiagnosticCategory Category,
    string Code,
    string Message,
    SourceLocation? Location)
{
    public override string ToString()
    {
        var prefix = Location is null ? string.Empty : $"{Location}: ";
        var severity = Severity == DiagnosticSeverity.Error ? "error" : "warning";
        return $"{prefix}{severity} {Code}: {Message}";
    }
}
