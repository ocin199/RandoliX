using RandoliX.Core.Abstractions.Diagnostics;
using RandoliX.Core.Slices.BindControlDeck.Inputs;
using RandoliX.Core.Slices.ParseControlDeck.Syntax;

namespace RandoliX.Core.Slices.BindControlDeck;

public sealed record BindControlDeckInput(ControlDeckDocument Document);

public sealed record BindControlDeckOutput(
    RandolixInput? Input,
    IReadOnlyList<Diagnostic> Diagnostics)
{
    public bool HasErrors => Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error);
}

public static class BindControlDeckHandler
{
    public static BindControlDeckOutput Handle(
        BindControlDeckInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.Document);

        var binder = new ControlDeckBinder(input.Document);
        var result = binder.Bind(cancellationToken);
        return new BindControlDeckOutput(result, binder.Diagnostics);
    }
}
