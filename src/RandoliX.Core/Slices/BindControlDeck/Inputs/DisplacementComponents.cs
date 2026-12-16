namespace RandoliX.Core.Slices.BindControlDeck.Inputs;

[Flags]
public enum DisplacementComponents
{
    None = 0,
    Ux = 1 << 0,
    Uy = 1 << 1,
    Uz = 1 << 2,
    MagnitudeRms = 1 << 3,
}
