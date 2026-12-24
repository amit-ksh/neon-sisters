using System;
using NeonSisters.Gestures;

namespace NeonSisters.Core;

/// <summary>
/// The tutorial without words (docs/BOOTH.md section 3): hold still, close the fist on two cans, open the palm before a
/// tomato lands. A picture that is not solved moves on by itself, so nobody gets stuck. The first one also calibrates.
/// </summary>
public sealed class TutorialGuide
{
    /// <summary>Longest time for one picture, its applause included.</summary>
    public const double PictureSeconds = 5.0;

    /// <summary>A solved picture stays this long, so the player sees that it worked.</summary>
    public const double ApplauseSeconds = 0.6;

    /// <summary>From the throw until the tomato lands. Longer than any warning in the fight.</summary>
    public const double FlightSeconds = 2.2;

    public const int CanCount = 2;
    public const double CanY = 0.42;

    /// <summary>How far beside a can the aim may be, in picture heights. Nobody should miss here.</summary>
    public const double CanReach = 0.17;

    private const double Epsilon = 1e-9;
    private const double PictureAspect = 16.0 / 9;
    private const double SecondsBetweenTomatoes = 0.3;

    private readonly CalibrationTracker _calibration = new();
    private readonly bool[] _isCanBurst = new bool[CanCount];
    private double _pictureFor;
    private double _solvedFor;
    private double _flightFor;
    private bool _hasSeenHand;

    public TutorialPicture Picture { get; private set; }

    /// <summary>All three pictures are done.</summary>
    public bool IsDone { get; private set; }

    /// <summary>The player did what the picture asked for.</summary>
    public bool IsSolved { get; private set; }

    /// <summary>0 to 1: how long the hand was still.</summary>
    public double StillProgress { get; private set; }

    /// <summary>0 to 1 while the tomato flies, above 1 for a moment after it has landed.</summary>
    public double TomatoProgress => _flightFor / FlightSeconds;

    /// <summary>The result of the first picture. Good to use when <see cref="Step"/> has returned true.</summary>
    public ActiveZone Zone => _calibration.Zone;
    public float HandSize => _calibration.HandSize;

    private bool IsTimeUp => _pictureFor >= PictureSeconds - Epsilon;

    public static double CanX(int can) => can == 0 ? 0.38 : 0.62;

    public bool IsCanBurst(int can) => _isCanBurst[can];

    /// <summary>Things done right so far: every can, the calibration and the stopped tomato.</summary>
    public int Cheers => (_isCanBurst[0] ? 1 : 0) + (_isCanBurst[1] ? 1 : 0) + (IsSolved && Picture != TutorialPicture.CloseFist ? 1 : 0);

    public void Reset()
    {
        _calibration.Reset();
        _hasSeenHand = false;
        Array.Clear(_isCanBurst);
        StillProgress = 0;
        IsDone = false;
        Show(TutorialPicture.HoldStill);
    }

    /// <summary>Returns true once, when the calibration has a result.</summary>
    public bool Step(double deltaSeconds, in TutorialInput input)
    {
        if (IsDone)
        {
            return false;
        }

        _pictureFor += deltaSeconds;
        var isCalibrated = false;
        if (IsSolved)
        {
            _solvedFor += deltaSeconds;
        }
        else
        {
            switch (Picture)
            {
                case TutorialPicture.HoldStill:
                    isCalibrated = HoldStill(deltaSeconds, input);
                    break;
                case TutorialPicture.CloseFist:
                    BurstCans(input);
                    break;
                default:
                    ThrowTomatoes(deltaSeconds, input);
                    break;
            }
        }

        if (_solvedFor >= ApplauseSeconds || IsTimeUp)
        {
            IsDone = Picture == TutorialPicture.OpenPalm;
            Show(IsDone ? Picture : Picture + 1);
        }

        return isCalibrated;
    }

    private void Show(TutorialPicture picture)
    {
        Picture = picture;
        IsSolved = false;
        _pictureFor = 0;
        _solvedFor = 0;
        _flightFor = 0;
    }

    private bool HoldStill(double deltaSeconds, in TutorialInput input)
    {
        _calibration.Update(input.Hand, deltaSeconds, input.IsHandNew);
        // A visit may begin with a click although the player stands there with a raised hand: then the hand is measured,
        // also when the tracker loses it for a moment.
        _hasSeenHand |= input.Hand is { IsTracked: true, IsLowered: false };
        if (input.IsMouse && !_hasSeenHand)
        {
            // Nothing to measure, but the picture is shown as long as it takes to understand it.
            StillProgress = Math.Min(1, _pictureFor / CalibrationTracker.SteadySeconds);
            IsSolved = StillProgress >= 1;
            return false;
        }

        if (IsTimeUp)
        {
            _calibration.GiveUp();
        }

        StillProgress = _calibration.Progress;
        IsSolved = _calibration is { IsDone: true, HasResult: true };
        return IsSolved;
    }

    private void BurstCans(in TutorialInput input)
    {
        IsSolved = true;
        for (var can = 0; can < CanCount; can++)
        {
            var dx = (input.AimX - CanX(can)) * PictureAspect;
            var dy = input.AimY - CanY;
            _isCanBurst[can] |= input.IsShooting && dx * dx + dy * dy <= CanReach * CanReach;
            IsSolved &= _isCanBurst[can];
        }
    }

    private void ThrowTomatoes(double deltaSeconds, in TutorialInput input)
    {
        var wasFlying = _flightFor < FlightSeconds;
        _flightFor += deltaSeconds;
        if (wasFlying && _flightFor >= FlightSeconds)
        {
            // In the fight a missing hand guards too, but here somebody has to open one.
            IsSolved = input.IsGuarding && (input.IsMouse || input.Hand.IsTracked);
        }
        else if (_flightFor >= FlightSeconds + SecondsBetweenTomatoes)
        {
            _flightFor = 0;
        }
    }
}
