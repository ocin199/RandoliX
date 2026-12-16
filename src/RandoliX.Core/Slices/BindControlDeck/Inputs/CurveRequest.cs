namespace RandoliX.Core.Slices.BindControlDeck.Inputs;

public sealed record CurveRequest(
    long? NodeId,
    string? Selection,
    string Name);
