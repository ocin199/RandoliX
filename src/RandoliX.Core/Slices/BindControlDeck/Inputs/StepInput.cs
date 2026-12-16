namespace RandoliX.Core.Slices.BindControlDeck.Inputs;

public sealed record StepInput(
    string Name,
    string OutputDirectory,
    Excitation Excitation,
    IReadOnlyList<ResVecStaticResult> StaticResults);
