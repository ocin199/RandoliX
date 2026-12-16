using RandoliX.Core.Abstractions.Diagnostics;

namespace RandoliX.Console.Diagnostics;

public static class ConsoleDiagnosticRenderer
{
    public static void Render(IReadOnlyList<Diagnostic> diagnostics, TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(diagnostics);
        ArgumentNullException.ThrowIfNull(writer);

        foreach (var diagnostic in diagnostics)
        {
            writer.WriteLine(diagnostic.ToString());
        }
    }
}
