using NeonSisters.Gestures;

namespace NeonSisters.Core;

/// <summary>What <see cref="TutorialGuide"/> needs to know each frame.</summary>
/// <param name="Hand">The player's hand, for the calibration.</param>
/// <param name="IsMouse">The mouse has the aim. There may still be a hand in the picture.</param>
/// <param name="AimX">0 to 1 across the picture.</param>
/// <param name="AimY">0 to 1 down the picture.</param>
/// <param name="IsShooting">Fist or left button.</param>
/// <param name="IsGuarding">Open palm, no hand, or right button.</param>
/// <param name="IsHandNew">The hand comes from a new picture of the camera, it is not only remembered.</param>
public readonly record struct TutorialInput(HandReading Hand, bool IsMouse, double AimX, double AimY, bool IsShooting, bool IsGuarding, bool IsHandNew = true);
