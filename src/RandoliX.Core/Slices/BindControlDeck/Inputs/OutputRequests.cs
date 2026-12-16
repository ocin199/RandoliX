namespace RandoliX.Core.Slices.BindControlDeck.Inputs;

public sealed record OutputRequests(
    DisplacementComponents Displacement,
    StressComponents Stress,
    IReadOnlyList<CurveRequest> Curves);
