using System;
using System.Numerics;

namespace NeonSisters.Fx;

/// <summary>
/// All drawn effects of a fight, without allocations. Some run by themselves (<see cref="Add"/>), others are held up
/// anew in every frame by the thing they belong to (<see cref="Hold"/>).
/// </summary>
public sealed class EffectPool
{
    public const int Capacity = 96;
    public const int HeldCapacity = 32;

    /// <summary>
    /// No effect is bigger than this share of its distance: then it covers less than a quarter of the picture, however
    /// near it is (docs/ART_STYLE.md section 6).
    /// </summary>
    public const float LargestShare = 0.28f;

    /// <summary>A hoop sweeps over the picture and would count as two or three flashes, so it stays under 1.5 % of the picture.</summary>
    public const float LargestHoopShare = 0.2f;

    /// <summary>A lump of slag right before the sister. Bigger, it alone would be a flash, and a volley has three.</summary>
    public const float LargestSlagShare = 0.095f;

    /// <summary>A dull hoop that shows the reach of a blow is thin and no flash; this only keeps it in the picture.</summary>
    public const float LargestReachShare = 0.9f;

    /// <summary>Up to this share of its distance an effect is a spark: it covers less than 1.5 % of the picture.</summary>
    public const float QuietShare = 0.06f;

    private readonly Effect[] _effects = new Effect[Capacity];
    private readonly Effect[] _held = new Effect[HeldCapacity];
    private int _next;
    private int _heldCount;

    public EffectPool() => Clear();

    /// <summary>Where the viewer stands, in battle coordinates.</summary>
    public Vector3 Eye { get; set; } = new(0, 2.2f, 0);

    public FlashBudget Flashes { get; } = new();

    /// <summary>All places of the pool. Look at <see cref="Effect.IsVisible"/>.</summary>
    public ReadOnlySpan<Effect> Running => _effects;
    public ReadOnlySpan<Effect> Held => _held.AsSpan(0, _heldCount);

    /// <summary>
    /// Starts an effect. When all places are taken, the oldest one ends. When a lot flashes already, a big one is small or dull.
    /// </summary>
    public void Add(Effect effect)
    {
        effect.Size = Fit(effect);
        if (effect.IsFlat)
        {
            Flashes.Spend();
        }
        else if (effect.Along == Vector3.Zero && effect.Paint != EffectPaint.Soot && effect.Paint != EffectPaint.DullBrass)
        {
            var quiet = QuietShare * Vector3.Distance(effect.Place, Eye);
            if (effect.Size > quiet && !Flashes.Take(-effect.Age))
            {
                if (effect.ShowsReach)
                {
                    effect.Paint = EffectPaint.DullBrass;
                }
                else
                {
                    effect.Size = quiet;
                }
            }
        }

        _effects[_next] = effect;
        _next = (_next + 1) % Capacity;
    }

    /// <summary>Shows an effect in this frame only.</summary>
    public void Hold(Effect effect)
    {
        if (_heldCount < HeldCapacity)
        {
            effect.Size = Fit(effect);
            _held[_heldCount++] = effect;
        }
    }

    /// <summary>Call at the beginning of a frame, before anything is held up.</summary>
    public void Step(double deltaSeconds)
    {
        _heldCount = 0;
        Flashes.Step(deltaSeconds);
        for (var index = 0; index < Capacity; index++)
        {
            ref var effect = ref _effects[index];
            effect.Age += deltaSeconds;
            if (effect.IsVisible)
            {
                effect.Place += effect.Velocity * (float)deltaSeconds;
                effect.Size += effect.Growth * (float)deltaSeconds;
                effect.Size = Fit(effect);
            }
        }
    }

    public void Clear()
    {
        _heldCount = 0;
        Flashes.Clear();
        Array.Fill(_effects, new Effect { Age = double.PositiveInfinity });
    }

    /// <summary>What lies on the street is seen from the side, and a streak is thin: they cover little.</summary>
    private float Fit(in Effect effect) => effect.IsFlat || effect.Along != Vector3.Zero
        ? effect.Size
        : Math.Min(effect.Size, LargestShareOf(effect) * Vector3.Distance(effect.Place, Eye));

    private static float LargestShareOf(in Effect effect) =>
        effect.ShowsReach ? LargestReachShare
        : effect.Drawing == Drawing.Ring ? LargestHoopShare
        : effect.Drawing == Drawing.Slag ? LargestSlagShare
        : LargestShare;
}
