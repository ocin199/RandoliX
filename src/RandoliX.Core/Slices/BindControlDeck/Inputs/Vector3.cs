namespace RandoliX.Core.Slices.BindControlDeck.Inputs;

public readonly record struct Vector3(double X, double Y, double Z)
{
    public double Norm => Math.Sqrt((X * X) + (Y * Y) + (Z * Z));

    public Vector3 Normalized()
    {
        var norm = Norm;
        return new Vector3(X / norm, Y / norm, Z / norm);
    }
}
