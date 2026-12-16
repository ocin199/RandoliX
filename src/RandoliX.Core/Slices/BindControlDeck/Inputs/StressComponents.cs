namespace RandoliX.Core.Slices.BindControlDeck.Inputs;

[Flags]
public enum StressComponents
{
    None = 0,
    Sxx = 1 << 0,
    Syy = 1 << 1,
    Szz = 1 << 2,
    Sxy = 1 << 3,
    Syz = 1 << 4,
    Szx = 1 << 5,
    VonMisesRms = 1 << 6,
}
