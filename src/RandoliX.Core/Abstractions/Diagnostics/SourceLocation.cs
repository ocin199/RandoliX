namespace RandoliX.Core.Abstractions.Diagnostics;

public sealed record SourceLocation(string File, int Line, int Column)
{
    public override string ToString() => $"{File}:{Line}:{Column}";
}
