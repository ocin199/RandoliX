using Microsoft.Extensions.Logging.Abstractions;
using RandoliX.Core.Abstractions.Diagnostics;
using RandoliX.Core.Test.TestInfrastructure;

namespace RandoliX.Core.Test;

public sealed class RandolixPipelineTests
{
    private const string ValidDeck = """
        *JOB, demo
        *GRAVITY, 9806.65
        *DAMPINGCONSTANT, 0.02
        *PSD, ground, "Ground motion"
        *PSDPOINT, ground, 1.0, 0.01
        *PSDPOINT, ground, 10.0, 0.1
        *OUTPUTDISP, ux, usum
        *STEP, x
        *EXCITATION, ground, 1, 0, 0
        *END STEP
        """;

    [Fact]
    public void RunsParseAndBindOnValidDeck()
    {
        var fileSystem = new InMemoryDeckFileSystem();
        var path = fileSystem.Add("case/deck.inp", ValidDeck);

        var result = RandolixPipeline.Run(path, fileSystem, NullLogger.Instance);

        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.Diagnostics));
        Assert.NotNull(result.Input);
        Assert.Equal("demo", result.Input!.JobName);
        Assert.Single(result.Input.Steps);
        Assert.DoesNotContain(result.Diagnostics, d => d.Severity == DiagnosticSeverity.Error);
    }

    [Fact]
    public void FailsWhenControlDeckIsMissing()
    {
        var fileSystem = new InMemoryDeckFileSystem();
        var path = Path.Combine(fileSystem.Root, "missing.inp");

        var result = RandolixPipeline.Run(path, fileSystem, NullLogger.Instance);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Input);
        Assert.Contains(result.Diagnostics, d => d.Code == "RX0004" && d.Category == DiagnosticCategory.Io);
    }

    [Fact]
    public void FailsOnParseErrors()
    {
        var fileSystem = new InMemoryDeckFileSystem();
        var path = fileSystem.Add("case/deck.inp", "1.0, 2.0\n");

        var result = RandolixPipeline.Run(path, fileSystem, NullLogger.Instance);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Diagnostics, d => d.Code == "RX0011");
    }

    [Fact]
    public void FailsOnBindErrors()
    {
        var fileSystem = new InMemoryDeckFileSystem();
        var path = fileSystem.Add("case/deck.inp", ValidDeck.Replace("*GRAVITY, 9806.65\n", string.Empty));

        var result = RandolixPipeline.Run(path, fileSystem, NullLogger.Instance);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Input);
        Assert.Contains(result.Diagnostics, d => d.Code == "RX0145");
    }

    [Fact]
    public void ReportsDiagnosticsWithSourceLocations()
    {
        var fileSystem = new InMemoryDeckFileSystem();
        var path = fileSystem.Add("case/deck.inp", ValidDeck.Replace("*GRAVITY, 9806.65", "*GRAVITY, -1"));

        var result = RandolixPipeline.Run(path, fileSystem, NullLogger.Instance);

        Assert.False(result.IsSuccess);
        var diagnostic = Assert.Single(result.Diagnostics, d => d.Code == "RX0112");
        Assert.NotNull(diagnostic.Location);
        Assert.Equal(path, diagnostic.Location!.File);
        Assert.Equal(2, diagnostic.Location.Line);
    }

    [Fact]
    public void HonorsCancellation()
    {
        var fileSystem = new InMemoryDeckFileSystem();
        var path = fileSystem.Add("case/deck.inp", ValidDeck);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            RandolixPipeline.Run(
                path,
                fileSystem,
                NullLogger.Instance,
                cancellationToken: cts.Token));
    }
}
