namespace RandoliX.Core.Slices.BindControlDeck.Inputs;

public abstract record DampingSpec;

public sealed record ConstantDamping(double Zeta) : DampingSpec;

public sealed record RayleighDamping(double Alpha, double Beta) : DampingSpec;
