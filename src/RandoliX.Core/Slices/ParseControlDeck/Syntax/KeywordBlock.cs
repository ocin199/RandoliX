using RandoliX.Core.Abstractions.Diagnostics;

namespace RandoliX.Core.Slices.ParseControlDeck.Syntax;

public sealed record KeywordBlock(
    string Keyword,
    string RawKeyword,
    IReadOnlyList<string> Fields,
    IReadOnlyList<DataLine> DataLines,
    SourceLocation Location);
