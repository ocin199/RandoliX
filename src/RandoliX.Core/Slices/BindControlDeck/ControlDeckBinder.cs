using System.Globalization;
using RandoliX.Core.Abstractions.Diagnostics;
using RandoliX.Core.Slices.BindControlDeck.Inputs;
using RandoliX.Core.Slices.ParseControlDeck.Syntax;

namespace RandoliX.Core.Slices.BindControlDeck;

internal sealed class ControlDeckBinder
{
    private readonly ControlDeckDocument _document;
    private readonly DiagnosticBag _diagnostics = new();
    private readonly Dictionary<string, SourceLocation> _seenSingular = new(StringComparer.Ordinal);
    private readonly List<PsdBuilder> _spectra = [];
    private readonly List<PsdPointBuilder> _points = [];
    private readonly List<StepBuilder> _steps = [];
    private readonly List<CurveRequest> _curves = [];
    private readonly HashSet<string> _curveNames = new(StringComparer.OrdinalIgnoreCase);

    private string? _jobName;
    private double? _gravity;
    private bool _outputDirectorySpecified;
    private string? _outputDirectory;
    private DampingSpec? _damping;
    private bool _dampingSpecified;
    private CombinationMethod _combination = CombinationMethod.Full;
    private bool _resVec;
    private DisplacementComponents _displacementComponents;
    private StressComponents _stressComponents;

    public ControlDeckBinder(ControlDeckDocument document)
    {
        _document = document;
    }

    public IReadOnlyList<Diagnostic> Diagnostics => _diagnostics.Items;

    public RandolixInput? Bind(CancellationToken cancellationToken)
    {
        StepBuilder? currentStep = null;

        foreach (var block in _document.Blocks)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (block.DataLines.Count > 0)
            {
                _diagnostics.Error(
                    "RX0106",
                    $"*{block.RawKeyword} does not accept data lines.",
                    block.DataLines[0].Location);
            }

            switch (block.Keyword)
            {
                case "STEP":
                    if (currentStep is not null)
                    {
                        _diagnostics.Error("RX0100", "Nested *STEP is not allowed.", block.Location);
                        break;
                    }

                    currentStep = ParseStepHeader(block);
                    break;

                case "ENDSTEP":
                    if (currentStep is null)
                    {
                        _diagnostics.Error("RX0101", "*END STEP without an open *STEP.", block.Location);
                        break;
                    }

                    if (block.Fields.Count > 0)
                    {
                        _diagnostics.Error("RX0102", "*END STEP does not take fields.", block.Location);
                    }

                    _steps.Add(currentStep);
                    currentStep = null;
                    break;

                case "EXCITATION":
                case "RESVECSTATICRESULT":
                    if (currentStep is null)
                    {
                        _diagnostics.Error(
                            "RX0103",
                            $"*{block.RawKeyword} is only allowed inside *STEP.",
                            block.Location);
                        break;
                    }

                    HandleStepKeyword(currentStep, block);
                    break;

                case "OUTDIR":
                    if (currentStep is not null)
                    {
                        HandleStepOutputDirectory(currentStep, block);
                    }
                    else
                    {
                        HandleGlobalOutputDirectory(block);
                    }

                    break;

                default:
                    if (currentStep is not null)
                    {
                        if (IsKnownGlobalKeyword(block.Keyword))
                        {
                            _diagnostics.Error(
                                "RX0104",
                                $"*{block.RawKeyword} is not allowed inside *STEP.",
                                block.Location);
                        }
                        else
                        {
                            _diagnostics.Error(
                                "RX0107",
                                $"Unknown keyword '*{block.RawKeyword}'.",
                                block.Location);
                        }

                        break;
                    }

                    HandleGlobalKeyword(block);
                    break;
            }
        }

        if (currentStep is not null)
        {
            _diagnostics.Error("RX0105", "A *STEP block was not closed with *END STEP.", currentStep.Location);
        }

        return Finish();
    }

    private void HandleGlobalKeyword(KeywordBlock block)
    {
        switch (block.Keyword)
        {
            case "JOB":
                HandleJob(block);
                break;
            case "GRAVITY":
                HandleGravity(block);
                break;
            case "PSD":
                HandlePsd(block);
                break;
            case "PSDPOINT":
                HandlePsdPoint(block);
                break;
            case "DAMPINGCONSTANT":
                HandleDampingConstant(block);
                break;
            case "DAMPINGRAYLEIGH":
                HandleDampingRayleigh(block);
                break;
            case "COMBINATION":
                HandleCombination(block);
                break;
            case "RESVEC":
                HandleResVec(block);
                break;
            case "OUTPUTDISP":
                HandleOutputDisplacement(block);
                break;
            case "OUTPUTSTRESS":
                HandleOutputStress(block);
                break;
            case "OUTCURVE":
                HandleOutputCurve(block);
                break;
            default:
                _diagnostics.Error("RX0107", $"Unknown keyword '*{block.RawKeyword}'.", block.Location);
                break;
        }
    }

    private void HandleStepKeyword(StepBuilder step, KeywordBlock block)
    {
        switch (block.Keyword)
        {
            case "EXCITATION":
                HandleExcitation(step, block);
                break;
            case "RESVECSTATICRESULT":
                HandleResVecStaticResult(step, block);
                break;
        }
    }

    private static bool IsKnownGlobalKeyword(string keyword)
        => keyword is "JOB" or "GRAVITY" or "PSD" or "PSDPOINT" or "DAMPINGCONSTANT"
            or "DAMPINGRAYLEIGH" or "COMBINATION" or "RESVEC" or "OUTPUTDISP"
            or "OUTPUTSTRESS" or "OUTCURVE";

    private void HandleJob(KeywordBlock block)
    {
        if (!MarkSingular("JOB", block.Location) || !TryGetExactFieldCount(block, 1))
        {
            return;
        }

        var name = block.Fields[0];
        if (!IsSafeName(name))
        {
            _diagnostics.Error(
                "RX0111",
                $"Invalid job name '{name}'. Allowed characters: letters, digits, '_', '-', '.'.",
                block.Location);
            return;
        }

        _jobName = name;
    }

    private void HandleGravity(KeywordBlock block)
    {
        if (!MarkSingular("GRAVITY", block.Location)
            || !TryGetExactFieldCount(block, 1)
            || !TryGetDouble(block, 0, out var gravity))
        {
            return;
        }

        if (!(gravity > 0))
        {
            _diagnostics.Error("RX0112", "*GRAVITY must be positive.", block.Location);
            return;
        }

        _gravity = gravity;
    }

    private void HandlePsd(KeywordBlock block)
    {
        if (!TryGetExactFieldCount(block, 2))
        {
            return;
        }

        var shortName = block.Fields[0];
        var displayName = block.Fields[1];

        if (!IsSafeName(shortName))
        {
            _diagnostics.Error(
                "RX0113",
                $"Invalid PSD short name '{shortName}'. Allowed characters: letters, digits, '_', '-', '.'.",
                block.Location);
            return;
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            _diagnostics.Error("RX0114", "PSD display name must not be empty.", block.Location);
            return;
        }

        if (_spectra.Any(s => string.Equals(s.ShortName, shortName, StringComparison.OrdinalIgnoreCase)))
        {
            _diagnostics.Error("RX0115", $"Duplicate PSD short name '{shortName}'.", block.Location);
            return;
        }

        _spectra.Add(new PsdBuilder(shortName, displayName, block.Location));
    }

    private void HandlePsdPoint(KeywordBlock block)
    {
        if (!TryGetExactFieldCount(block, 3))
        {
            return;
        }

        var shortName = block.Fields[0];
        if (!IsSafeName(shortName))
        {
            _diagnostics.Error(
                "RX0113",
                $"Invalid PSD short name '{shortName}'. Allowed characters: letters, digits, '_', '-', '.'.",
                block.Location);
            return;
        }

        if (!TryGetDouble(block, 1, out var frequency) || !TryGetDouble(block, 2, out var value))
        {
            return;
        }

        if (frequency < 0)
        {
            _diagnostics.Error("RX0116", "PSD frequency must be non-negative.", block.Location);
            return;
        }

        if (value < 0)
        {
            _diagnostics.Error("RX0117", "PSD value must be non-negative.", block.Location);
            return;
        }

        _points.Add(new PsdPointBuilder(shortName, frequency, value, block.Location));
    }

    private void HandleDampingConstant(KeywordBlock block)
    {
        if (!BeginDamping(block)
            || !TryGetExactFieldCount(block, 1)
            || !TryGetDouble(block, 0, out var zeta))
        {
            return;
        }

        if (!(zeta > 0 && zeta < 1))
        {
            _diagnostics.Error("RX0118", "Damping ratio must satisfy 0 < zeta < 1.", block.Location);
            return;
        }

        _damping = new ConstantDamping(zeta);
    }

    private void HandleDampingRayleigh(KeywordBlock block)
    {
        if (!BeginDamping(block)
            || !TryGetExactFieldCount(block, 2)
            || !TryGetDouble(block, 0, out var alpha)
            || !TryGetDouble(block, 1, out var beta))
        {
            return;
        }

        if (alpha < 0 || beta < 0)
        {
            _diagnostics.Error("RX0120", "Rayleigh coefficients must be non-negative.", block.Location);
            return;
        }

        if (alpha == 0 && beta == 0)
        {
            _diagnostics.Error("RX0121", "At least one Rayleigh coefficient must be positive.", block.Location);
            return;
        }

        _damping = new RayleighDamping(alpha, beta);
    }

    private bool BeginDamping(KeywordBlock block)
    {
        if (_dampingSpecified)
        {
            _diagnostics.Error("RX0119", "Only one damping definition is allowed.", block.Location);
            return false;
        }

        _dampingSpecified = true;
        return true;
    }

    private void HandleCombination(KeywordBlock block)
    {
        if (!MarkSingular("COMBINATION", block.Location) || !TryGetExactFieldCount(block, 1))
        {
            return;
        }

        var raw = block.Fields[0];
        if (raw.Equals("FULL", StringComparison.OrdinalIgnoreCase))
        {
            _combination = CombinationMethod.Full;
        }
        else if (raw.Equals("SRSS", StringComparison.OrdinalIgnoreCase))
        {
            _combination = CombinationMethod.Srss;
        }
        else if (raw.Equals("CQC", StringComparison.OrdinalIgnoreCase))
        {
            _combination = CombinationMethod.Cqc;
        }
        else if (raw.Equals("ABS", StringComparison.OrdinalIgnoreCase))
        {
            _combination = CombinationMethod.Abs;
        }
        else
        {
            _diagnostics.Error("RX0122", $"Unknown combination method '{raw}'.", block.Location);
        }
    }

    private void HandleResVec(KeywordBlock block)
    {
        if (!MarkSingular("RESVEC", block.Location)
            || !TryGetExactFieldCount(block, 1)
            || !TryGetBool(block, 0, out var resVec))
        {
            return;
        }

        _resVec = resVec;
    }

    private void HandleOutputDisplacement(KeywordBlock block)
    {
        if (!MarkSingular("OUTPUTDISP", block.Location))
        {
            return;
        }

        if (block.Fields.Count == 0)
        {
            _diagnostics.Error("RX0123", "*OUTPUTDISP requires at least one component.", block.Location);
            return;
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var components = DisplacementComponents.None;
        foreach (var field in block.Fields)
        {
            if (!seen.Add(field))
            {
                _diagnostics.Error("RX0124", $"Duplicate displacement component '{field}'.", block.Location);
                continue;
            }

            if (field.Equals("ux", StringComparison.OrdinalIgnoreCase))
            {
                components |= DisplacementComponents.Ux;
            }
            else if (field.Equals("uy", StringComparison.OrdinalIgnoreCase))
            {
                components |= DisplacementComponents.Uy;
            }
            else if (field.Equals("uz", StringComparison.OrdinalIgnoreCase))
            {
                components |= DisplacementComponents.Uz;
            }
            else if (field.Equals("usum", StringComparison.OrdinalIgnoreCase))
            {
                components |= DisplacementComponents.MagnitudeRms;
            }
            else
            {
                _diagnostics.Error("RX0125", $"Unknown displacement component '{field}'.", block.Location);
            }
        }

        _displacementComponents = components;
    }

    private void HandleOutputStress(KeywordBlock block)
    {
        if (!MarkSingular("OUTPUTSTRESS", block.Location))
        {
            return;
        }

        if (block.Fields.Count == 0)
        {
            _diagnostics.Error("RX0126", "*OUTPUTSTRESS requires at least one component.", block.Location);
            return;
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var components = StressComponents.None;
        foreach (var field in block.Fields)
        {
            if (!seen.Add(field))
            {
                _diagnostics.Error("RX0127", $"Duplicate stress component '{field}'.", block.Location);
                continue;
            }

            if (field.Equals("sx", StringComparison.OrdinalIgnoreCase))
            {
                components |= StressComponents.Sxx;
            }
            else if (field.Equals("sy", StringComparison.OrdinalIgnoreCase))
            {
                components |= StressComponents.Syy;
            }
            else if (field.Equals("sz", StringComparison.OrdinalIgnoreCase))
            {
                components |= StressComponents.Szz;
            }
            else if (field.Equals("txy", StringComparison.OrdinalIgnoreCase))
            {
                components |= StressComponents.Sxy;
            }
            else if (field.Equals("txz", StringComparison.OrdinalIgnoreCase))
            {
                components |= StressComponents.Szx;
            }
            else if (field.Equals("tyz", StringComparison.OrdinalIgnoreCase))
            {
                components |= StressComponents.Syz;
            }
            else if (field.Equals("smises", StringComparison.OrdinalIgnoreCase))
            {
                components |= StressComponents.VonMisesRms;
            }
            else
            {
                _diagnostics.Error("RX0128", $"Unknown stress component '{field}'.", block.Location);
            }
        }

        _stressComponents = components;
    }

    private void HandleOutputCurve(KeywordBlock block)
    {
        if (block.Fields.Count == 0)
        {
            _diagnostics.Error("RX0129", "*OUTCURVE requires NODE or SELECTION.", block.Location);
            return;
        }

        var kind = block.Fields[0];
        if (kind.Equals("NODE", StringComparison.OrdinalIgnoreCase))
        {
            if (!TryGetExactFieldCount(block, 3))
            {
                return;
            }

            if (!long.TryParse(block.Fields[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var nodeId)
                || nodeId <= 0)
            {
                _diagnostics.Error("RX0130", $"Invalid node id '{block.Fields[1]}'.", block.Location);
                return;
            }

            var name = block.Fields[2];
            if (string.IsNullOrWhiteSpace(name))
            {
                _diagnostics.Error("RX0131", "Curve name must not be empty.", block.Location);
                return;
            }

            if (!_curveNames.Add(name))
            {
                _diagnostics.Error("RX0132", $"Duplicate curve name '{name}'.", block.Location);
                return;
            }

            _curves.Add(new CurveRequest(nodeId, null, name));
            return;
        }

        if (kind.Equals("SELECTION", StringComparison.OrdinalIgnoreCase))
        {
            if (!TryGetExactFieldCount(block, 2))
            {
                return;
            }

            var selection = block.Fields[1];
            if (string.IsNullOrWhiteSpace(selection))
            {
                _diagnostics.Error("RX0133", "Selection name must not be empty.", block.Location);
                return;
            }

            if (!_curveNames.Add(selection))
            {
                _diagnostics.Error("RX0132", $"Duplicate curve name '{selection}'.", block.Location);
                return;
            }

            _curves.Add(new CurveRequest(null, selection, selection));
            return;
        }

        _diagnostics.Error("RX0134", $"*OUTCURVE expects NODE or SELECTION, got '{kind}'.", block.Location);
    }

    private void HandleGlobalOutputDirectory(KeywordBlock block)
    {
        if (!MarkSingular("OUTDIR", block.Location))
        {
            return;
        }

        if (block.Fields.Count > 1)
        {
            _diagnostics.Error("RX0135", "*OUTDIR accepts at most one field.", block.Location);
            return;
        }

        _outputDirectorySpecified = true;
        _outputDirectory = block.Fields.Count == 0 ? null : block.Fields[0];
    }

    private void HandleStepOutputDirectory(StepBuilder step, KeywordBlock block)
    {
        if (step.OutputDirectorySpecified)
        {
            _diagnostics.Error("RX0136", "Only one *OUTDIR per *STEP is allowed.", block.Location);
            return;
        }

        if (block.Fields.Count > 1)
        {
            _diagnostics.Error("RX0135", "*OUTDIR accepts at most one field.", block.Location);
            return;
        }

        step.OutputDirectorySpecified = true;
        step.OutputDirectory = block.Fields.Count == 0 ? null : block.Fields[0];
    }

    private StepBuilder ParseStepHeader(KeywordBlock block)
    {
        var step = new StepBuilder(block.Location);
        if (block.Fields.Count != 1)
        {
            _diagnostics.Error("RX0137", "*STEP expects exactly one field: the step name.", block.Location);
            return step;
        }

        var name = block.Fields[0];
        if (!IsSafeName(name))
        {
            _diagnostics.Error(
                "RX0138",
                $"Invalid step name '{name}'. Allowed characters: letters, digits, '_', '-', '.'.",
                block.Location);
            return step;
        }

        step.Name = name;
        return step;
    }

    private void HandleExcitation(StepBuilder step, KeywordBlock block)
    {
        if (step.ExcitationSpecified)
        {
            _diagnostics.Error("RX0139", "Only one *EXCITATION per *STEP is allowed.", block.Location);
            return;
        }

        step.ExcitationSpecified = true;
        if (!TryGetExactFieldCount(block, 4)
            || !TryGetDouble(block, 1, out var x)
            || !TryGetDouble(block, 2, out var y)
            || !TryGetDouble(block, 3, out var z))
        {
            return;
        }

        var direction = new Vector3(x, y, z);
        if (direction.Norm <= 0)
        {
            _diagnostics.Error("RX0140", "Excitation direction must not be a zero vector.", block.Location);
            return;
        }

        step.Excitation = new Excitation(block.Fields[0], direction.Normalized());
        step.ExcitationLocation = block.Location;
    }

    private void HandleResVecStaticResult(StepBuilder step, KeywordBlock block)
    {
        if (!TryGetExactFieldCount(block, 2))
        {
            return;
        }

        if (!TryParseAxis(block.Fields[0], out var axis))
        {
            _diagnostics.Error("RX0141", $"Unknown axis '{block.Fields[0]}'.", block.Location);
            return;
        }

        if (!step.StaticAxes.Add(axis))
        {
            _diagnostics.Error("RX0142", $"Duplicate static result for axis {axis}.", block.Location);
            return;
        }

        var path = block.Fields[1];
        if (string.IsNullOrWhiteSpace(path))
        {
            _diagnostics.Error("RX0143", "Static result path must not be empty.", block.Location);
            return;
        }

        step.StaticResults.Add(new ResVecStaticResult(axis, path));
    }

    private RandolixInput? Finish()
    {
        if (_jobName is null)
        {
            _diagnostics.Error("RX0144", "Missing required *JOB.", null);
        }

        if (_gravity is null)
        {
            _diagnostics.Error("RX0145", "Missing required *GRAVITY.", null);
        }

        if (!_dampingSpecified)
        {
            _diagnostics.Error("RX0146", "Missing required damping definition.", null);
        }

        if (_steps.Count == 0)
        {
            _diagnostics.Error("RX0147", "At least one *STEP is required.", null);
        }

        var stepNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var step in _steps)
        {
            if (step.Name.Length > 0 && !stepNames.Add(step.Name))
            {
                _diagnostics.Error("RX0148", $"Duplicate step name '{step.Name}'.", step.Location);
            }
        }

        var spectra = BuildSpectra();
        ValidateSpectrumReferences(spectra);

        var deckDirectory = GetDeckDirectory();
        var globalOutputDirectory = ResolveGlobalOutputDirectory(deckDirectory);
        var steps = BuildSteps(deckDirectory, globalOutputDirectory, spectra);

        ValidateResVec();

        if (_diagnostics.HasErrors)
        {
            return null;
        }

        return new RandolixInput(
            _document.ControlDeckPath,
            _jobName!,
            _gravity!.Value,
            globalOutputDirectory,
            spectra,
            _damping!,
            _combination,
            _resVec,
            steps,
            new OutputRequests(_displacementComponents, _stressComponents, _curves));
    }

    private List<PsdDefinition> BuildSpectra()
    {
        var spectra = new List<PsdDefinition>();
        foreach (var spectrum in _spectra)
        {
            var points = _points
                .Where(p => string.Equals(p.ShortName, spectrum.ShortName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (points.Count < 2)
            {
                _diagnostics.Error(
                    "RX0149",
                    $"PSD '{spectrum.ShortName}' needs at least two points.",
                    spectrum.Location);
            }

            for (var i = 1; i < points.Count; i++)
            {
                if (points[i].Frequency <= points[i - 1].Frequency)
                {
                    _diagnostics.Error(
                        "RX0150",
                        $"PSD '{spectrum.ShortName}' frequencies must be strictly increasing.",
                        points[i].Location);
                }
            }

            if (points.Count > 0 && points.All(p => p.Value <= 0))
            {
                _diagnostics.Error(
                    "RX0151",
                    $"PSD '{spectrum.ShortName}' must have a positive value.",
                    spectrum.Location);
            }

            spectra.Add(new PsdDefinition(
                spectrum.ShortName,
                spectrum.DisplayName,
                points.Select(p => new PsdPoint(p.Frequency, p.Value)).ToList()));
        }

        return spectra;
    }

    private void ValidateSpectrumReferences(List<PsdDefinition> spectra)
    {
        foreach (var point in _points)
        {
            if (!spectra.Any(s => string.Equals(s.ShortName, point.ShortName, StringComparison.OrdinalIgnoreCase)))
            {
                _diagnostics.Error(
                    "RX0152",
                    $"PSD point references unknown spectrum '{point.ShortName}'.",
                    point.Location);
            }
        }

        foreach (var step in _steps)
        {
            if (step.Excitation is null)
            {
                continue;
            }

            if (!spectra.Any(s => string.Equals(s.ShortName, step.Excitation.Spectrum, StringComparison.OrdinalIgnoreCase)))
            {
                _diagnostics.Error(
                    "RX0153",
                    $"Excitation in step '{step.Name}' references unknown spectrum '{step.Excitation.Spectrum}'.",
                    step.ExcitationLocation ?? step.Location);
            }
        }
    }

    private List<StepInput> BuildSteps(
        string deckDirectory,
        string globalOutputDirectory,
        IReadOnlyList<PsdDefinition> spectra)
    {
        var steps = new List<StepInput>();
        foreach (var step in _steps)
        {
            if (step.Excitation is null)
            {
                _diagnostics.Error("RX0154", $"Step '{step.Name}' has no *EXCITATION.", step.Location);
                continue;
            }

            var outputDirectory = string.IsNullOrWhiteSpace(step.OutputDirectory)
                ? globalOutputDirectory
                : ResolvePath(step.OutputDirectory, globalOutputDirectory, step.Location);

            var canonicalSpectrum = spectra
                .FirstOrDefault(s => string.Equals(s.ShortName, step.Excitation.Spectrum, StringComparison.OrdinalIgnoreCase))
                ?.ShortName ?? step.Excitation.Spectrum;

            var staticResults = step.StaticResults
                .Select(result => new ResVecStaticResult(
                    result.Axis,
                    ResolvePath(result.Path, deckDirectory, step.Location)))
                .ToList();

            steps.Add(new StepInput(
                step.Name,
                outputDirectory,
                new Excitation(canonicalSpectrum, step.Excitation.Direction),
                staticResults));
        }

        return steps;
    }

    private void ValidateResVec()
    {
        if (_resVec)
        {
            if (_combination != CombinationMethod.Full)
            {
                _diagnostics.Error(
                    "RX0155",
                    "Residual correction requires *COMBINATION FULL.",
                    _seenSingular.TryGetValue("COMBINATION", out var location) ? location : null);
            }

            if (_stressComponents != StressComponents.None)
            {
                foreach (var step in _steps)
                {
                    if (step.Excitation is null)
                    {
                        continue;
                    }

                    foreach (var axis in GetRequiredAxes(step.Excitation.Direction))
                    {
                        if (!step.StaticAxes.Contains(axis))
                        {
                            _diagnostics.Error(
                                "RX0156",
                                $"Step '{step.Name}' is missing a static result for axis {axis}.",
                                step.Location);
                        }
                    }
                }
            }
        }
        else
        {
            foreach (var step in _steps)
            {
                if (step.StaticResults.Count > 0)
                {
                    _diagnostics.Error(
                        "RX0157",
                        $"Step '{step.Name}' has *RESVECSTATICRESULT but *RESVEC is NO.",
                        step.Location);
                }
            }
        }
    }

    private static IEnumerable<Axis> GetRequiredAxes(Vector3 direction)
    {
        if (Math.Abs(direction.X) > 1e-12)
        {
            yield return Axis.X;
        }

        if (Math.Abs(direction.Y) > 1e-12)
        {
            yield return Axis.Y;
        }

        if (Math.Abs(direction.Z) > 1e-12)
        {
            yield return Axis.Z;
        }
    }

    private string GetDeckDirectory()
    {
        var directory = Path.GetDirectoryName(_document.ControlDeckPath);
        return string.IsNullOrEmpty(directory) ? Path.GetFullPath(".") : directory;
    }

    private string ResolveGlobalOutputDirectory(string deckDirectory)
    {
        if (!_outputDirectorySpecified || string.IsNullOrWhiteSpace(_outputDirectory))
        {
            return deckDirectory;
        }

        return ResolvePath(
            _outputDirectory,
            deckDirectory,
            _seenSingular.TryGetValue("OUTDIR", out var location) ? location : null);
    }

    private string ResolvePath(string path, string baseDirectory, SourceLocation? location)
    {
        try
        {
            return Path.IsPathRooted(path)
                ? Path.GetFullPath(path)
                : Path.GetFullPath(Path.Combine(baseDirectory, path));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            _diagnostics.Error("RX0158", $"Invalid path '{path}': {ex.Message}", location);
            return path;
        }
    }

    private bool MarkSingular(string keyword, SourceLocation location)
    {
        if (_seenSingular.TryGetValue(keyword, out var first))
        {
            _diagnostics.Error(
                "RX0108",
                $"Duplicate *{keyword}. It was first defined at {first}.",
                location);
            return false;
        }

        _seenSingular[keyword] = location;
        return true;
    }

    private bool TryGetExactFieldCount(KeywordBlock block, int expected)
    {
        if (block.Fields.Count == expected)
        {
            return true;
        }

        _diagnostics.Error(
            "RX0109",
            $"*{block.RawKeyword} expects {expected} field(s), got {block.Fields.Count}.",
            block.Location);
        return false;
    }

    private bool TryGetField(KeywordBlock block, int index, out string value)
    {
        if (index < block.Fields.Count)
        {
            value = block.Fields[index];
            return true;
        }

        value = string.Empty;
        _diagnostics.Error(
            "RX0110",
            $"*{block.RawKeyword} is missing field {index + 1}.",
            block.Location);
        return false;
    }

    private bool TryGetDouble(KeywordBlock block, int index, out double value)
    {
        value = 0;
        if (!TryGetField(block, index, out var raw))
        {
            return false;
        }

        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            || !double.IsFinite(value))
        {
            _diagnostics.Error("RX0159", $"Invalid number '{raw}' in *{block.RawKeyword}.", block.Location);
            return false;
        }

        return true;
    }

    private bool TryGetBool(KeywordBlock block, int index, out bool value)
    {
        value = false;
        if (!TryGetField(block, index, out var raw))
        {
            return false;
        }

        if (raw.Equals("YES", StringComparison.OrdinalIgnoreCase)
            || raw.Equals("TRUE", StringComparison.OrdinalIgnoreCase)
            || raw == "1")
        {
            value = true;
            return true;
        }

        if (raw.Equals("NO", StringComparison.OrdinalIgnoreCase)
            || raw.Equals("FALSE", StringComparison.OrdinalIgnoreCase)
            || raw == "0")
        {
            value = false;
            return true;
        }

        _diagnostics.Error("RX0160", $"Invalid boolean '{raw}' in *{block.RawKeyword}.", block.Location);
        return false;
    }

    private static bool TryParseAxis(string raw, out Axis axis)
    {
        if (raw.Equals("X", StringComparison.OrdinalIgnoreCase))
        {
            axis = Axis.X;
            return true;
        }

        if (raw.Equals("Y", StringComparison.OrdinalIgnoreCase))
        {
            axis = Axis.Y;
            return true;
        }

        if (raw.Equals("Z", StringComparison.OrdinalIgnoreCase))
        {
            axis = Axis.Z;
            return true;
        }

        axis = default;
        return false;
    }

    private static bool IsSafeName(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value is "." or "..")
        {
            return false;
        }

        if (value.EndsWith('.') || value.EndsWith(' '))
        {
            return false;
        }

        foreach (var c in value)
        {
            if (c is '/' or '\\')
            {
                return false;
            }

            if (!(char.IsLetterOrDigit(c) || c is '_' or '-' or '.'))
            {
                return false;
            }
        }

        return true;
    }

    private sealed record PsdBuilder(string ShortName, string DisplayName, SourceLocation Location);

    private sealed record PsdPointBuilder(
        string ShortName,
        double Frequency,
        double Value,
        SourceLocation Location);

    private sealed class StepBuilder
    {
        public StepBuilder(SourceLocation location)
        {
            Location = location;
        }

        public SourceLocation Location { get; }

        public string Name { get; set; } = string.Empty;

        public bool OutputDirectorySpecified { get; set; }

        public string? OutputDirectory { get; set; }

        public bool ExcitationSpecified { get; set; }

        public Excitation? Excitation { get; set; }

        public SourceLocation? ExcitationLocation { get; set; }

        public List<ResVecStaticResult> StaticResults { get; } = [];

        public HashSet<Axis> StaticAxes { get; } = [];
    }
}
