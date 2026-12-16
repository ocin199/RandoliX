using RandoliX.Core.Slices.ParseControlDeck;
using RandoliX.Core.Test.TestInfrastructure;

namespace RandoliX.Core.Test;

public sealed class ParseControlDeckTests
{
    private static ParseControlDeckOutput Parse(string deck)
    {
        var fileSystem = new InMemoryDeckFileSystem();
        var path = fileSystem.Add("deck.inp", deck);
        return ParseControlDeckHandler.Handle(new ParseControlDeckInput(path, fileSystem));
    }

    [Fact]
    public void ParsesKeywordsAndFields()
    {
        var output = Parse("*JOB, job\n*PSD, spec1, \"Boden\"\n");

        Assert.False(output.HasErrors);
        Assert.Equal(2, output.Document.Blocks.Count);
        Assert.Equal("JOB", output.Document.Blocks[0].Keyword);
        Assert.Equal(new[] { "job" }, output.Document.Blocks[0].Fields);
        Assert.Equal("PSD", output.Document.Blocks[1].Keyword);
        Assert.Equal(new[] { "spec1", "Boden" }, output.Document.Blocks[1].Fields);
    }

    [Fact]
    public void SkipsCommentsAndBlankLines()
    {
        var output = Parse("** comment\n\n*JOB, job\n");

        Assert.False(output.HasErrors);
        Assert.Single(output.Document.Blocks);
    }

    [Fact]
    public void JoinsContinuationLines()
    {
        var output = Parse("*PSD, spec1,\n  \"Boden\"\n");

        Assert.False(output.HasErrors);
        var block = Assert.Single(output.Document.Blocks);
        Assert.Equal(new[] { "spec1", "Boden" }, block.Fields);
    }

    [Fact]
    public void KeepsCommasInsideQuotes()
    {
        var output = Parse("*PSD, spec1, \"Boden, horizontal\"\n");

        Assert.False(output.HasErrors);
        Assert.Equal("Boden, horizontal", output.Document.Blocks[0].Fields[1]);
    }

    [Fact]
    public void UnescapesDoubledQuotes()
    {
        var output = Parse("*PSD, spec1, \"Boden \"\"A\"\"\"\n");

        Assert.False(output.HasErrors);
        Assert.Equal("Boden \"A\"", output.Document.Blocks[0].Fields[1]);
    }

    [Fact]
    public void NormalizesKeywordWhitespace()
    {
        var output = Parse("*END STEP\n");

        Assert.False(output.HasErrors);
        Assert.Equal("ENDSTEP", output.Document.Blocks[0].Keyword);
    }

    [Fact]
    public void ReportsDataLineWithoutKeyword()
    {
        var output = Parse("10.0, 0.01\n");

        Assert.True(output.HasErrors);
        Assert.Contains(output.Diagnostics, d => d.Code == "RX0011");
    }

    [Fact]
    public void ReportsUnterminatedQuote()
    {
        var output = Parse("*PSD, spec1, \"Boden\n");

        Assert.True(output.HasErrors);
        Assert.Contains(output.Diagnostics, d => d.Code == "RX0012");
    }

    [Fact]
    public void ReportsMissingFile()
    {
        var fileSystem = new InMemoryDeckFileSystem();
        var output = ParseControlDeckHandler.Handle(
            new ParseControlDeckInput(Path.Combine(fileSystem.Root, "missing.inp"), fileSystem));

        Assert.True(output.HasErrors);
        Assert.Contains(output.Diagnostics, d => d.Code == "RX0004");
    }

    [Fact]
    public void ReportsContinuationFollowedByKeyword()
    {
        var output = Parse("*PSD, spec1,\n*JOB, job\n");

        Assert.True(output.HasErrors);
        Assert.Contains(output.Diagnostics, d => d.Code == "RX0003");
    }
}
