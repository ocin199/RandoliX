using RandoliX.Core.Abstractions.Diagnostics;
using RandoliX.Core.Slices.BindControlDeck;
using RandoliX.Core.Slices.BindControlDeck.Inputs;
using RandoliX.Core.Slices.ParseControlDeck;
using RandoliX.Core.Test.TestInfrastructure;

namespace RandoliX.Core.Test;

public sealed class BindControlDeckTests
{
    private const string GoldenDeck = """
        *JOB, demo
        *GRAVITY, 9806.65
        *DAMPINGCONSTANT, 0.02
        *PSD, ground, "Ground motion"
        *PSDPOINT, ground, 1.0, 0.01
        *PSDPOINT, ground, 10.0, 0.1
        *PSDPOINT, ground, 100.0, 0.01
        *COMBINATION, FULL
        *RESVEC, YES
        *OUTPUTDISP, ux, uy, uz, usum
        *OUTPUTSTRESS, sx, sy, sz, txy, txz, tyz, smises
        *OUTCURVE, NODE, 42, "tip-x"
        *OUTCURVE, SELECTION, "NALL"
        *STEP, x
        *EXCITATION, ground, 1, 0, 0
        *RESVECSTATICRESULT, X, static_x.frd
        *END STEP
        *STEP, y
        *EXCITATION, ground, 0, 1, 0
        *RESVECSTATICRESULT, Y, static_y.frd
        *END STEP
        """;

    private const string MinimalDeck = """
        *JOB, demo
        *GRAVITY, 1
        *DAMPINGRAYLEIGH, 0.1, 0.001
        *PSD, s, "S"
        *PSDPOINT, s, 1, 1
        *PSDPOINT, s, 2, 1
        *STEP, only
        *EXCITATION, s, 0, 0, 1
        *END STEP
        """;

    private static BindControlDeckOutput Bind(string deck, string deckPath = "case/deck.inp")
    {
        var fileSystem = new InMemoryDeckFileSystem();
        var path = fileSystem.Add(deckPath, deck);
        var parse = ParseControlDeckHandler.Handle(new ParseControlDeckInput(path, fileSystem));
        Assert.False(parse.HasErrors, "The test deck must parse cleanly.");
        return BindControlDeckHandler.Handle(new BindControlDeckInput(parse.Document));
    }

    private static string DeckDirectory(string deckPath = "case/deck.inp")
        => Path.GetDirectoryName(new InMemoryDeckFileSystem().GetFullPath(deckPath))!;

    private static void AssertError(BindControlDeckOutput output, string code)
    {
        Assert.True(output.HasErrors);
        Assert.Contains(output.Diagnostics, d => d.Severity == DiagnosticSeverity.Error && d.Code == code);
        Assert.Null(output.Input);
    }

    [Fact]
    public void BindsGoldenDeck()
    {
        var output = Bind(GoldenDeck);

        Assert.False(output.HasErrors, string.Join(Environment.NewLine, output.Diagnostics));
        var input = Assert.IsType<RandolixInput>(output.Input);

        Assert.Equal("demo", input.JobName);
        Assert.Equal(9806.65, input.Gravity);
        Assert.Equal(CombinationMethod.Full, input.Combination);
        Assert.True(input.ResVec);
        Assert.IsType<ConstantDamping>(input.Damping);

        var spectrum = Assert.Single(input.Spectra);
        Assert.Equal("ground", spectrum.ShortName);
        Assert.Equal("Ground motion", spectrum.DisplayName);
        Assert.Equal(3, spectrum.Points.Count);
        Assert.Equal(new PsdPoint(10.0, 0.1), spectrum.Points[1]);

        Assert.Equal(2, input.Steps.Count);
        Assert.Equal("x", input.Steps[0].Name);
        Assert.Equal(new Vector3(1, 0, 0), input.Steps[0].Excitation.Direction);
        Assert.Equal(new Vector3(0, 1, 0), input.Steps[1].Excitation.Direction);

        var displacement = input.Output.Displacement;
        Assert.True(displacement.HasFlag(DisplacementComponents.Ux));
        Assert.True(displacement.HasFlag(DisplacementComponents.Uy));
        Assert.True(displacement.HasFlag(DisplacementComponents.Uz));
        Assert.True(displacement.HasFlag(DisplacementComponents.MagnitudeRms));

        var stress = input.Output.Stress;
        Assert.True(stress.HasFlag(StressComponents.Sxx));
        Assert.True(stress.HasFlag(StressComponents.Syy));
        Assert.True(stress.HasFlag(StressComponents.Szz));
        Assert.True(stress.HasFlag(StressComponents.Sxy));
        Assert.True(stress.HasFlag(StressComponents.Syz));
        Assert.True(stress.HasFlag(StressComponents.Szx));
        Assert.True(stress.HasFlag(StressComponents.VonMisesRms));

        Assert.Equal(2, input.Output.Curves.Count);
        Assert.Equal(42L, input.Output.Curves[0].NodeId);
        Assert.Equal("tip-x", input.Output.Curves[0].Name);
        Assert.Null(input.Output.Curves[0].Selection);
        Assert.Equal("NALL", input.Output.Curves[1].Selection);
        Assert.Null(input.Output.Curves[1].NodeId);
    }

    [Fact]
    public void AppliesDocumentedDefaults()
    {
        var output = Bind(MinimalDeck);

        Assert.False(output.HasErrors, string.Join(Environment.NewLine, output.Diagnostics));
        var input = Assert.IsType<RandolixInput>(output.Input);

        Assert.Equal(CombinationMethod.Full, input.Combination);
        Assert.False(input.ResVec);
        Assert.Equal(DisplacementComponents.None, input.Output.Displacement);
        Assert.Equal(StressComponents.None, input.Output.Stress);
        Assert.Empty(input.Output.Curves);
        Assert.Equal(DeckDirectory(), input.OutputDirectory);
    }

    [Fact]
    public void ResolvesPathsRelativeToDeckDirectory()
    {
        var output = Bind(MinimalDeck);

        var input = Assert.IsType<RandolixInput>(output.Input);
        var deckDirectory = DeckDirectory();

        Assert.Equal(deckDirectory, input.OutputDirectory);
        Assert.Equal(deckDirectory, input.Steps[0].OutputDirectory);
    }

    [Fact]
    public void ResolvesGlobalOutputDirectory()
    {
        var deck = MinimalDeck.Replace("*JOB, demo", "*JOB, demo\n*OUTDIR, results");

        var output = Bind(deck);

        Assert.False(output.HasErrors);
        var input = Assert.IsType<RandolixInput>(output.Input);
        var expected = Path.GetFullPath(Path.Combine(DeckDirectory(), "results"));

        Assert.Equal(expected, input.OutputDirectory);
        Assert.Equal(expected, input.Steps[0].OutputDirectory);
    }

    [Fact]
    public void StepOutputDirectoryOverridesGlobalOutputDirectory()
    {
        var deck = MinimalDeck
            .Replace("*JOB, demo", "*JOB, demo\n*OUTDIR, results")
            .Replace("*EXCITATION, s, 0, 0, 1", "*OUTDIR, case_only\n*EXCITATION, s, 0, 0, 1");

        var output = Bind(deck);

        Assert.False(output.HasErrors);
        var input = Assert.IsType<RandolixInput>(output.Input);

        Assert.Equal(Path.GetFullPath(Path.Combine(DeckDirectory(), "results")), input.OutputDirectory);
        Assert.Equal(
            Path.GetFullPath(Path.Combine(input.OutputDirectory, "case_only")),
            input.Steps[0].OutputDirectory);
    }

    [Fact]
    public void EmptyStepOutputDirectoryFallsBackToGlobalOutputDirectory()
    {
        var deck = MinimalDeck.Replace("*EXCITATION, s, 0, 0, 1", "*OUTDIR\n*EXCITATION, s, 0, 0, 1");

        var output = Bind(deck);

        Assert.False(output.HasErrors);
        var input = Assert.IsType<RandolixInput>(output.Input);
        Assert.Equal(input.OutputDirectory, input.Steps[0].OutputDirectory);
    }

    [Fact]
    public void NormalizesObliqueExcitationDirection()
    {
        var deck = MinimalDeck.Replace("*EXCITATION, s, 0, 0, 1", "*EXCITATION, s, 1, 1, 0");

        var output = Bind(deck);

        var input = Assert.IsType<RandolixInput>(output.Input);
        var direction = input.Steps[0].Excitation.Direction;

        Assert.Equal(Math.Sqrt(0.5), direction.X, 12);
        Assert.Equal(Math.Sqrt(0.5), direction.Y, 12);
        Assert.Equal(0, direction.Z, 12);
    }

    [Fact]
    public void ReportsMissingJob()
    {
        var deck = MinimalDeck.Replace("*JOB, demo\n", string.Empty);
        AssertError(Bind(deck), "RX0144");
    }

    [Fact]
    public void ReportsMissingGravity()
    {
        var deck = MinimalDeck.Replace("*GRAVITY, 1\n", string.Empty);
        AssertError(Bind(deck), "RX0145");
    }

    [Fact]
    public void ReportsMissingDamping()
    {
        var deck = MinimalDeck.Replace("*DAMPINGRAYLEIGH, 0.1, 0.001\n", string.Empty);
        AssertError(Bind(deck), "RX0146");
    }

    [Fact]
    public void ReportsMissingStep()
    {
        var deck = """
            *JOB, demo
            *GRAVITY, 1
            *DAMPINGCONSTANT, 0.01
            """;
        AssertError(Bind(deck), "RX0147");
    }

    [Fact]
    public void ReportsUnclosedStep()
    {
        var deck = MinimalDeck.Replace("*END STEP", string.Empty);
        AssertError(Bind(deck), "RX0105");
    }

    [Fact]
    public void ReportsDuplicateStepName()
    {
        var deck = """
            *JOB, demo
            *GRAVITY, 1
            *DAMPINGCONSTANT, 0.01
            *PSD, s, "S"
            *PSDPOINT, s, 1, 1
            *PSDPOINT, s, 2, 1
            *STEP, load
            *EXCITATION, s, 1, 0, 0
            *END STEP
            *STEP, LOAD
            *EXCITATION, s, 0, 1, 0
            *END STEP
            """;
        AssertError(Bind(deck), "RX0148");
    }

    [Fact]
    public void ReportsNonPositiveGravity()
    {
        var deck = MinimalDeck.Replace("*GRAVITY, 1", "*GRAVITY, 0");
        AssertError(Bind(deck), "RX0112");
    }

    [Fact]
    public void ReportsZeroExcitationDirection()
    {
        var deck = MinimalDeck.Replace("*EXCITATION, s, 0, 0, 1", "*EXCITATION, s, 0, 0, 0");
        AssertError(Bind(deck), "RX0140");
    }

    [Fact]
    public void ReportsUnknownCombinationMethod()
    {
        var deck = MinimalDeck.Replace("*JOB, demo", "*JOB, demo\n*COMBINATION, QUADRATIC");
        AssertError(Bind(deck), "RX0122");
    }

    [Fact]
    public void ReportsDuplicateSingularKeyword()
    {
        var deck = MinimalDeck.Replace("*JOB, demo", "*JOB, demo\n*JOB, other");
        AssertError(Bind(deck), "RX0108");
    }

    [Fact]
    public void ReportsBothDampingDefinitions()
    {
        var deck = MinimalDeck.Replace(
            "*DAMPINGRAYLEIGH, 0.1, 0.001",
            "*DAMPINGRAYLEIGH, 0.1, 0.001\n*DAMPINGCONSTANT, 0.02");
        AssertError(Bind(deck), "RX0119");
    }

    [Fact]
    public void ReportsUnknownKeyword()
    {
        var deck = MinimalDeck.Replace("*JOB, demo", "*JOB, demo\n*FREQUENCY, 10");
        AssertError(Bind(deck), "RX0107");
    }

    [Fact]
    public void ReportsGlobalKeywordInsideStep()
    {
        var deck = MinimalDeck.Replace("*EXCITATION, s, 0, 0, 1", "*GRAVITY, 1\n*EXCITATION, s, 0, 0, 1");
        AssertError(Bind(deck), "RX0104");
    }

    [Fact]
    public void ReportsDataLinesOnKeywords()
    {
        var deck = MinimalDeck.Replace("*JOB, demo", "*JOB, demo\n1.0, 2.0");
        AssertError(Bind(deck), "RX0106");
    }

    [Fact]
    public void ReportsUnknownSpectrumReference()
    {
        var deck = MinimalDeck.Replace("*EXCITATION, s, 0, 0, 1", "*EXCITATION, missing, 0, 0, 1");
        AssertError(Bind(deck), "RX0153");
    }

    [Fact]
    public void ReportsSpectrumWithTooFewPoints()
    {
        var deck = MinimalDeck.Replace("*PSDPOINT, s, 2, 1\n", string.Empty);
        AssertError(Bind(deck), "RX0149");
    }

    [Fact]
    public void ReportsNonIncreasingFrequencies()
    {
        var deck = MinimalDeck.Replace("*PSDPOINT, s, 2, 1", "*PSDPOINT, s, 1, 1");
        AssertError(Bind(deck), "RX0150");
    }

    [Fact]
    public void ReportsSpectrumWithoutPositiveValue()
    {
        var deck = MinimalDeck
            .Replace("*PSDPOINT, s, 1, 1", "*PSDPOINT, s, 1, 0")
            .Replace("*PSDPOINT, s, 2, 1", "*PSDPOINT, s, 2, 0");
        AssertError(Bind(deck), "RX0151");
    }

    [Fact]
    public void ReportsNegativePsdValue()
    {
        var deck = MinimalDeck.Replace("*PSDPOINT, s, 2, 1", "*PSDPOINT, s, 2, -1");
        AssertError(Bind(deck), "RX0117");
    }

    [Fact]
    public void ReportsResVecWithNonFullCombination()
    {
        var deck = MinimalDeck
            .Replace("*JOB, demo", "*JOB, demo\n*COMBINATION, CQC\n*RESVEC, YES");
        AssertError(Bind(deck), "RX0155");
    }

    [Fact]
    public void ReportsStaticResultWithoutResVec()
    {
        var deck = MinimalDeck.Replace(
            "*EXCITATION, s, 0, 0, 1",
            "*EXCITATION, s, 0, 0, 1\n*RESVECSTATICRESULT, Z, static.frd");
        AssertError(Bind(deck), "RX0157");
    }

    [Fact]
    public void ReportsMissingStaticResultForExcitedAxis()
    {
        var deck = MinimalDeck
            .Replace("*JOB, demo", "*JOB, demo\n*RESVEC, YES\n*OUTPUTSTRESS, sx")
            .Replace("*EXCITATION, s, 0, 0, 1", "*EXCITATION, s, 1, 0, 0");
        AssertError(Bind(deck), "RX0156");
    }

    [Fact]
    public void AcceptsStaticResultForExcitedAxis()
    {
        var deck = MinimalDeck
            .Replace("*JOB, demo", "*JOB, demo\n*RESVEC, YES\n*OUTPUTSTRESS, sx")
            .Replace("*EXCITATION, s, 0, 0, 1", "*EXCITATION, s, 1, 0, 0\n*RESVECSTATICRESULT, X, static.frd");

        var output = Bind(deck);

        Assert.False(output.HasErrors, string.Join(Environment.NewLine, output.Diagnostics));
        var input = Assert.IsType<RandolixInput>(output.Input);
        var staticResult = Assert.Single(input.Steps[0].StaticResults);

        Assert.Equal(Axis.X, staticResult.Axis);
        Assert.Equal(Path.Combine(DeckDirectory(), "static.frd"), staticResult.Path);
    }

    [Fact]
    public void ReportsDuplicateStaticResultAxis()
    {
        var deck = MinimalDeck
            .Replace("*JOB, demo", "*JOB, demo\n*RESVEC, YES")
            .Replace(
                "*EXCITATION, s, 0, 0, 1",
                "*EXCITATION, s, 1, 0, 0\n*RESVECSTATICRESULT, X, a.frd\n*RESVECSTATICRESULT, X, b.frd");
        AssertError(Bind(deck), "RX0142");
    }

    [Fact]
    public void ReportsUnknownStressComponent()
    {
        var deck = MinimalDeck.Replace("*JOB, demo", "*JOB, demo\n*OUTPUTSTRESS, sx, sfoo");
        AssertError(Bind(deck), "RX0128");
    }

    [Fact]
    public void ReportsUnknownDisplacementComponent()
    {
        var deck = MinimalDeck.Replace("*JOB, demo", "*JOB, demo\n*OUTPUTDISP, ux, rot");
        AssertError(Bind(deck), "RX0125");
    }

    [Fact]
    public void ReportsInvalidCurveNode()
    {
        var deck = MinimalDeck.Replace("*JOB, demo", "*JOB, demo\n*OUTCURVE, NODE, 0, \"tip\"");
        AssertError(Bind(deck), "RX0130");
    }

    [Fact]
    public void ReportsDuplicateCurveName()
    {
        var deck = MinimalDeck.Replace(
            "*JOB, demo",
            "*JOB, demo\n*OUTCURVE, NODE, 1, \"tip\"\n*OUTCURVE, NODE, 2, \"TIP\"");
        AssertError(Bind(deck), "RX0132");
    }

    [Fact]
    public void ReportsInvalidStepName()
    {
        var deck = MinimalDeck.Replace("*STEP, only", "*STEP, bad name");
        AssertError(Bind(deck), "RX0138");
    }

    [Fact]
    public void ReportsMissingExcitation()
    {
        var deck = MinimalDeck.Replace("*EXCITATION, s, 0, 0, 1\n", string.Empty);
        AssertError(Bind(deck), "RX0154");
    }

    [Fact]
    public void ReportsNestedStep()
    {
        var deck = MinimalDeck.Replace(
            "*EXCITATION, s, 0, 0, 1",
            "*STEP, inner\n*EXCITATION, s, 0, 0, 1");
        AssertError(Bind(deck), "RX0100");
    }

    [Fact]
    public void KeepsDiagnosticsOnBindFailure()
    {
        var deck = MinimalDeck.Replace("*GRAVITY, 1\n", string.Empty);
        var output = Bind(deck);

        Assert.True(output.HasErrors);
        Assert.NotEmpty(output.Diagnostics);
        Assert.All(output.Diagnostics, d => Assert.Equal(DiagnosticSeverity.Error, d.Severity));
    }
}
