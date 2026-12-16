using RandoliX.Core.Abstractions.Diagnostics;

namespace RandoliX.Core.Slices.ParseControlDeck;

internal sealed record LogicalLine(string Text, SourceLocation Location);

internal static class ControlDeckLexer
{
    public static IReadOnlyList<LogicalLine> Lex(string text, string file, DiagnosticBag diagnostics)
    {
        var physicalLines = SplitPhysicalLines(text);
        var result = new List<LogicalLine>();

        var index = 0;
        while (index < physicalLines.Count)
        {
            var (lineNumber, raw) = physicalLines[index];
            var trimmedStart = raw.TrimStart();
            if (trimmedStart.Length == 0 || trimmedStart.StartsWith("**", StringComparison.Ordinal))
            {
                index++;
                continue;
            }

            var column = raw.Length - trimmedStart.Length + 1;
            var location = new SourceLocation(file, lineNumber, column);
            var builder = new System.Text.StringBuilder(trimmedStart.TrimEnd());
            index++;

            while (builder.Length > 0 && builder[^1] == ',')
            {
                while (index < physicalLines.Count)
                {
                    var (_, nextRaw) = physicalLines[index];
                    var nextTrimmed = nextRaw.TrimStart();
                    if (nextTrimmed.Length == 0 || nextTrimmed.StartsWith("**", StringComparison.Ordinal))
                    {
                        index++;
                        continue;
                    }

                    break;
                }

                if (index >= physicalLines.Count)
                {
                    diagnostics.Error("RX0002", "Continuation line is missing.", location);
                    break;
                }

                var (continuationLine, continuationRaw) = physicalLines[index];
                var continuationTrimmed = continuationRaw.TrimStart();
                if (continuationTrimmed.StartsWith('*'))
                {
                    var continuationColumn = continuationRaw.Length - continuationTrimmed.Length + 1;
                    diagnostics.Error(
                        "RX0003",
                        "A continuation line may not start a new keyword.",
                        new SourceLocation(file, continuationLine, continuationColumn));
                    break;
                }

                builder.Append(' ');
                builder.Append(continuationTrimmed.TrimEnd());
                index++;
            }

            result.Add(new LogicalLine(builder.ToString(), location));
        }

        return result;
    }

    private static List<(int LineNumber, string Text)> SplitPhysicalLines(string text)
    {
        if (text.Length > 0 && text[0] == '\uFEFF')
        {
            text = text[1..];
        }

        var normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
        var parts = normalized.Split('\n');
        var result = new List<(int, string)>(parts.Length);
        for (var i = 0; i < parts.Length; i++)
        {
            result.Add((i + 1, parts[i]));
        }

        return result;
    }
}
