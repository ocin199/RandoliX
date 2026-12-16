using RandoliX.Core.Abstractions.Diagnostics;

namespace RandoliX.Console;

public static class ExitCodes
{
    public const int Success = 0;
    public const int UserError = 1;
    public const int IoError = 2;
    public const int InternalError = 3;

    public static int FromDiagnostics(IReadOnlyList<Diagnostic> diagnostics)
    {
        ArgumentNullException.ThrowIfNull(diagnostics);

        if (diagnostics.Any(static d =>
                d.Severity == DiagnosticSeverity.Error && d.Category == DiagnosticCategory.Internal))
        {
            return InternalError;
        }

        if (diagnostics.Any(static d =>
                d.Severity == DiagnosticSeverity.Error
                && d.Category is DiagnosticCategory.Io or DiagnosticCategory.Environment))
        {
            return IoError;
        }

        return UserError;
    }
}
