using RandoliX.Core.Abstractions.Diagnostics;
using RandoliX.Core.Slices.BindControlDeck.Inputs;

namespace RandoliX.Core;

public sealed record RandolixRunResult(
    RandolixInput? Input,
    IReadOnlyList<Diagnostic> Diagnostics)
{
    public bool IsSuccess => Input is not null;

    public static RandolixRunResult Succeeded(RandolixInput input, IReadOnlyList<Diagnostic> diagnostics)
        => new(input, diagnostics);

    public static RandolixRunResult Failed(IReadOnlyList<Diagnostic> diagnostics)
        => new(null, diagnostics);
}
