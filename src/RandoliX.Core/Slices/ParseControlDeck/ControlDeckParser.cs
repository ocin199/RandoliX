using System.Text;
using RandoliX.Core.Abstractions.Diagnostics;
using RandoliX.Core.Slices.ParseControlDeck.Syntax;

namespace RandoliX.Core.Slices.ParseControlDeck;

internal static class ControlDeckParser
{
    public static ControlDeckDocument Parse(
        string controlDeckPath,
        IReadOnlyList<LogicalLine> lines,
        DiagnosticBag diagnostics)
    {
        var builders = new List<BlockBuilder>();
        BlockBuilder? current = null;

        foreach (var line in lines)
        {
            var text = line.Text.Trim();
            if (text.Length == 0)
            {
                continue;
            }

            if (text[0] == '*')
            {
                var commaIndex = FindFirstCommaOutsideQuotes(text);
                var rawKeyword = commaIndex < 0 ? text : text[..commaIndex];
                var remainder = commaIndex < 0 ? string.Empty : text[(commaIndex + 1)..];
                var keyword = NormalizeKeyword(rawKeyword);

                if (keyword.Length == 0)
                {
                    diagnostics.Error("RX0010", "Keyword name is empty.", line.Location);
                    current = null;
                    continue;
                }

                var fields = SplitFields(remainder, line.Location, diagnostics);
                current = new BlockBuilder(keyword, rawKeyword.TrimStart('*').Trim(), fields, line.Location);
                builders.Add(current);
                continue;
            }

            if (current is null)
            {
                diagnostics.Error("RX0011", "Data line without a preceding keyword.", line.Location);
                continue;
            }

            var dataFields = SplitFields(text, line.Location, diagnostics);
            current.DataLines.Add(new DataLine(dataFields, line.Location));
        }

        var blocks = builders.Select(builder => builder.ToBlock()).ToArray();
        return new ControlDeckDocument(controlDeckPath, blocks);
    }

    private static string NormalizeKeyword(string rawKeyword)
    {
        var trimmed = rawKeyword.Trim().TrimStart('*').Trim();
        var builder = new StringBuilder(trimmed.Length);
        foreach (var c in trimmed)
        {
            if (!char.IsWhiteSpace(c))
            {
                builder.Append(char.ToUpperInvariant(c));
            }
        }

        return builder.ToString();
    }

    private static int FindFirstCommaOutsideQuotes(string text)
    {
        var inQuotes = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < text.Length && text[i + 1] == '"')
                {
                    i++;
                    continue;
                }

                inQuotes = !inQuotes;
            }
            else if (c == ',' && !inQuotes)
            {
                return i;
            }
        }

        return -1;
    }

    private static List<string> SplitFields(string text, SourceLocation location, DiagnosticBag diagnostics)
    {
        var fields = new List<string>();
        if (text.Length == 0)
        {
            return fields;
        }

        var current = new StringBuilder();
        var inQuotes = false;
        var sawQuote = false;
        var quoteClosed = false;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                        continue;
                    }

                    inQuotes = false;
                    quoteClosed = true;
                    continue;
                }

                current.Append(c);
                continue;
            }

            if (c == '"')
            {
                if (quoteClosed)
                {
                    diagnostics.Error("RX0013", "Unexpected quote after a closed quoted field.", location);
                }

                if (!sawQuote && IsWhiteSpaceOnly(current))
                {
                    current.Clear();
                }

                inQuotes = true;
                sawQuote = true;
                continue;
            }

            if (c == ',')
            {
                fields.Add(sawQuote ? current.ToString() : current.ToString().Trim());
                current.Clear();
                sawQuote = false;
                quoteClosed = false;
                continue;
            }

            if (quoteClosed && !char.IsWhiteSpace(c))
            {
                diagnostics.Error("RX0013", "Unexpected character after a closed quoted field.", location);
                continue;
            }

            if (!quoteClosed)
            {
                current.Append(c);
            }
        }

        if (inQuotes)
        {
            diagnostics.Error("RX0012", "Unterminated quoted field.", location);
        }

        fields.Add(sawQuote ? current.ToString() : current.ToString().Trim());
        return fields;
    }

    private static bool IsWhiteSpaceOnly(StringBuilder builder)
    {
        for (var i = 0; i < builder.Length; i++)
        {
            if (!char.IsWhiteSpace(builder[i]))
            {
                return false;
            }
        }

        return true;
    }

    private sealed class BlockBuilder
    {
        public BlockBuilder(
            string keyword,
            string rawKeyword,
            IReadOnlyList<string> fields,
            SourceLocation location)
        {
            Keyword = keyword;
            RawKeyword = rawKeyword;
            Fields = fields;
            Location = location;
        }

        public string Keyword { get; }

        public string RawKeyword { get; }

        public IReadOnlyList<string> Fields { get; }

        public SourceLocation Location { get; }

        public List<DataLine> DataLines { get; } = [];

        public KeywordBlock ToBlock() => new(Keyword, RawKeyword, Fields, DataLines.ToArray(), Location);
    }
}
