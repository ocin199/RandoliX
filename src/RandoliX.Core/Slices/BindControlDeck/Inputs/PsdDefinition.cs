namespace RandoliX.Core.Slices.BindControlDeck.Inputs;

public sealed record PsdDefinition(
    string ShortName,
    string DisplayName,
    IReadOnlyList<PsdPoint> Points);
