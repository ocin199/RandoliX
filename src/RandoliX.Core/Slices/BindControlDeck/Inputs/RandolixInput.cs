namespace RandoliX.Core.Slices.BindControlDeck.Inputs;

public sealed record RandolixInput(
    string ControlDeckPath,
    string JobName,
    double Gravity,
    string OutputDirectory,
    IReadOnlyList<PsdDefinition> Spectra,
    DampingSpec Damping,
    CombinationMethod Combination,
    bool ResVec,
    IReadOnlyList<StepInput> Steps,
    OutputRequests Output);
