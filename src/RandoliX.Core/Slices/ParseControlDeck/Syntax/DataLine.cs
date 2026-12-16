using RandoliX.Core.Abstractions.Diagnostics;

namespace RandoliX.Core.Slices.ParseControlDeck.Syntax;

public sealed record DataLine(IReadOnlyList<string> Fields, SourceLocation Location);
