namespace NeonSisters.Tests;

/// <summary>
/// One hand to show to the code under test. X and Y are the middle knuckle. By default the tracker has no opinion
/// about the shape (Gesture "None"), as with most real hands. Turn = degrees around the forearm, Nod = degrees toward
/// the camera, Roll = degrees in the picture.
/// </summary>
internal sealed record TestHand(string Shape, double X = 0.5, double Y = 0.5, double Size = 0.08)
{
    public string Gesture { get; init; } = "None";
    public float Score { get; init; }
    public double Turn { get; init; }
    public double Nod { get; init; }
    public double Roll { get; init; }
}
