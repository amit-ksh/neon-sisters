using System;

namespace NeonSisters.Gestures;

/// <summary>
/// The part of the camera picture that maps to the whole screen. It is as big as a relaxed arm can reach with a bent
/// elbow, and it slides along like a mouse mat when the hand leaves it (docs/GESTURES.md section 3).
/// </summary>
public readonly record struct ActiveZone(double CenterX, double CenterY, double Width, double Height)
{
    public const double WidthPerHandSize = 3.5;
    public const double HeightPerHandSize = 3.0;
    public const double MinimumWidth = 0.17;
    public const double MaximumWidth = 0.62;
    public const double MinimumHeight = 0.14;
    public const double MaximumHeight = 0.53;

    /// <summary>How far past an edge the hand may go before the zone is dragged along, as a share of the zone.</summary>
    public const double Slack = 0.15;

    private const double DownShift = 0.02;
    private const double PictureEdge = 0.04;
    private const double Middle = 0.5;

    /// <summary>Centres the zone on a comfortable hand position. A hand that looks bigger is closer and gets a bigger zone.</summary>
    public static ActiveZone FromHand(double x, double y, double handSize)
    {
        var width = Math.Clamp(WidthPerHandSize * handSize, MinimumWidth, MaximumWidth);
        var height = Math.Clamp(HeightPerHandSize * handSize, MinimumHeight, MaximumHeight);
        return new ActiveZone(x, y + DownShift, width, height).KeptInsideThePicture();
    }

    /// <summary>The zone of a player who was not calibrated.</summary>
    public static ActiveZone InTheMiddle(double handSize) => FromHand(Middle, Middle - DownShift, handSize);

    /// <summary>Camera position to screen position, both 0..1. Positions outside the zone stick to the screen edge.</summary>
    public (double X, double Y) Map(double x, double y) =>
        (Math.Clamp((x - CenterX) / Width + Middle, 0, 1), Math.Clamp((y - CenterY) / Height + Middle, 0, 1));

    /// <summary>The same zone, dragged along if the hand is further outside than the slack allows.</summary>
    public ActiveZone Follow(double x, double y) =>
        MovedTo(Math.Clamp(CenterX, x - ReachX, x + ReachX), Math.Clamp(CenterY, y - ReachY, y + ReachY));

    /// <summary>
    /// The zone for a hand that has just come up. In a direction in which the zone does not reach it, the zone is centred
    /// on the hand. The other direction stays: a player who changes hands holds the new one at the same height.
    /// </summary>
    public ActiveZone Reaching(double x, double y) => MovedTo(
        Math.Abs(x - CenterX) > ReachX ? x : CenterX,
        Math.Abs(y - CenterY) > ReachY ? y + DownShift : CenterY);

    private double ReachX => Width * (Middle + Slack);
    private double ReachY => Height * (Middle + Slack);

    private ActiveZone MovedTo(double x, double y) =>
        this with { CenterX = x, CenterY = y } == this ? this : (this with { CenterX = x, CenterY = y }).KeptInsideThePicture();

    private ActiveZone KeptInsideThePicture() => this with
    {
        CenterX = Math.Clamp(CenterX, PictureEdge + Width / 2, 1 - PictureEdge - Width / 2),
        CenterY = Math.Clamp(CenterY, PictureEdge + Height / 2, 1 - PictureEdge - Height / 2)
    };
}
