using RandoliX.Core.Abstractions.Diagnostics;

namespace RandoliX.Core.Slices.ParseControlDeck.Syntax;

public sealed record ControlDeckDocument(
    string ControlDeckPath,
    IReadOnlyList<KeywordBlock> Blocks);
