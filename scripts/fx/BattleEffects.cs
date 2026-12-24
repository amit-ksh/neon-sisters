using System;
using System.Numerics;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>Which event has which drawing (docs/ART_STYLE.md section 6). Everything starts in the step of its event.</summary>
public sealed class BattleEffects(EffectPool pool, ScrapPile scrap)
{
    private const float TollMetres = 24f;
    private const float HitShare = 0.05f;
    private const float LandingMetres = 0.28f;

    /// <summary>Half of the cell to the rim of the last ring that is drawn on it.</summary>
    public const float RingRim = 0.82f;

    private static readonly Vector3 Iron = EffectPaint.Colour("6f7f86");
    private static readonly Vector3 Rust = EffectPaint.Colour("a4502e");

    private readonly Random _random = new(12);
    private int _nextRocket;

    /// <param name="item">What happened.</param>
    /// <param name="sister">Who fights.</param>
    /// <param name="muzzle">Where her weapon ends.</param>
    public void Note(in BattleEvent item, SisterId sister, Vector3 muzzle)
    {
        Breakage.Note(item, scrap);
        var place = item.Position;
        switch (item.Kind)
        {
            case BattleEventKind.ShotFired or BattleEventKind.JarFired:
                Show(Drawing.Spark, EffectPaint.Rivet, muzzle, 0.17f);
                break;
            case BattleEventKind.EnemyHit or BattleEventKind.ForemanHit:
                Hit(place);
                break;
            case BattleEventKind.ArmourHit:
                Show(Drawing.Spark, EffectPaint.Steel, Before(place, 0.7f), Far(place) * HitShare * 1.3f);
                scrap.Break(place, 1, Iron, 3, 0.5f);
                break;
            case BattleEventKind.ArmourBroken:
                Ring(place, 1.5f, EffectPaint.Steel);
                scrap.Break(place, 5, Iron, 4.5f, 1.2f);
                break;
            case BattleEventKind.JarBurst:
                Show(Drawing.Burst, EffectPaint.Jam, Before(place, 0.5f), Math.Max(1.1f, item.Value * 0.8f));
                break;
            case BattleEventKind.CarboyBurst:
                Show(Drawing.Splash, EffectPaint.Lime, Before(place, 0.4f) + new Vector3(0, 0.5f, 0), Math.Max(1.4f, item.Value));
                Show(Drawing.Splat, EffectPaint.Lime, Before(place, 0.3f), 1.1f);
                break;
            case BattleEventKind.SwingLanded:
                Reach(place, item.Value);
                break;
            case BattleEventKind.GreatTollLanded:
                Reach(place, item.Value);
                break;
            case BattleEventKind.RocketBurst:
                Show(Drawing.Firework, EffectPaint.Rockets[_nextRocket], Before(place, 0.6f), Math.Clamp(Far(place) * 0.11f, 0.6f, 2.4f));
                _nextRocket = (_nextRocket + 1) % EffectPaint.Rockets.Length;
                break;
            case BattleEventKind.PowerStarted when (PowerKind)(int)item.Value == PowerKind.Special && sister == SisterId.Oda:
                RollTheToll();
                break;
            case BattleEventKind.EnemyKilled:
                Break(place, item.EnemyKind);
                break;
            case BattleEventKind.SlagShotDown:
                Show(Drawing.Burst, EffectPaint.Slag, place, 0.6f);
                break;
            case BattleEventKind.SlagLanded or BattleEventKind.SlagCleared:
                // Small: the lump itself has just lit up the same place, and the guard or the red edge tells the rest.
                Show(Drawing.Splat, EffectPaint.Slag, place, LandingMetres);
                break;
            case BattleEventKind.GuardPerfect:
                // Small: the arc of the guard turns cream as well, and the lump flies back from the same place.
                Ring(place with { Z = Math.Min(place.Z, -4) }, 0.5f, EffectPaint.Cream);
                break;
            case BattleEventKind.GuardBroken:
                Show(Drawing.Splat, EffectPaint.Mint, muzzle, 0.4f);
                break;
            case BattleEventKind.ForemanSlammed:
                Show(Drawing.Smoke, EffectPaint.Smoke, place with { Y = 0.8f }, 1.6f);
                scrap.Break(place with { Y = 0.3f }, 5, Iron, 4);
                break;
            case BattleEventKind.KnuckleBroken:
                Show(Drawing.Burst, EffectPaint.Slag, Before(place, 1.2f), 1.6f);
                scrap.Break(place, 7, Rust, 5, 1.4f);
                break;
            case BattleEventKind.ForemanShiftStarted:
                Show(Drawing.Smoke, EffectPaint.Soot, Before(place, 1.4f) + new Vector3(-1.3f, 0.6f, 0), 1.5f);
                Show(Drawing.Smoke, EffectPaint.Soot, Before(place, 1.4f) + new Vector3(1.3f, 0.6f, 0), 1.5f, 0.08);
                scrap.Break(place, 6, Iron, 5, 1.3f);
                break;
            case BattleEventKind.ForemanDefeated:
                ShatterTheClock(place);
                break;
        }
    }

    private void Hit(Vector3 place)
    {
        var size = Far(place) * HitShare;
        // A light and a dark thing at the same place eight times a second would flicker.
        Show(Drawing.Splat, EffectPaint.Rivet, Before(place, 0.5f), size * 0.55f);
        Show(Drawing.Spark, EffectPaint.Rivet, Before(place, 0.7f), size);
    }

    private void Break(Vector3 place, EnemyKind kind)
    {
        var size = kind == EnemyKind.Boilerback ? 1.7f : 1f;
        Show(Drawing.Smoke, EffectPaint.Smoke, place + new Vector3(0, 0.2f, 0), size, 0, new Vector3(0, 0.7f, 0));
        Show(Drawing.Splat, EffectPaint.Soot, Before(place, 0.3f), size * 1.1f);
    }

    private void Ring(Vector3 place, float radius, EffectPaint paint) => Show(Drawing.Ring, paint, Before(place, 0.4f), radius / RingRim);

    /// <summary>Two brush rings that grow one after the other. The larger one is as big as the blow of the bell reaches.</summary>
    private void Reach(Vector3 place, float metres)
    {
        var middle = Before(place, 0.4f);
        var paint = metres / RingRim > EffectPool.LargestHoopShare * Far(middle) ? EffectPaint.DullBrass : EffectPaint.Brass;
        for (var number = 0; number < 2; number++)
        {
            pool.Add(new Effect
            {
                Drawing = Drawing.Ring,
                Paint = paint,
                Place = middle,
                Size = metres / RingRim * (1 - 0.22f * number),
                Roll = _random.NextSingle() * MathF.Tau,
                Age = -0.06 * number,
                ShowsReach = true
            });
        }
    }

    /// <summary>The Big Toll runs along the whole street: one broad ring, dull, because it fills the lower half of the picture.</summary>
    private void RollTheToll() => pool.Add(new Effect
    {
        Drawing = Drawing.Ring with { PerSecond = 14 },
        Paint = EffectPaint.Toll,
        Place = new Vector3(0, 0.12f, -3),
        Size = TollMetres / RingRim,
        IsFlat = true
    });

    private void ShatterTheClock(Vector3 place)
    {
        Show(Drawing.Burst, EffectPaint.Slag, Before(place, 1.5f), 3);
        Ring(place, 4.5f, EffectPaint.Brass);
        for (var number = 0; number < 5; number++)
        {
            var beside = new Vector3((number - 2) * 1.2f, -1.5f - 0.5f * (number % 2), 1.4f);
            Show(Drawing.Smoke, number % 2 == 0 ? EffectPaint.Soot : EffectPaint.Smoke, place + beside, 1.7f, 0.12 + 0.09 * number, new Vector3(0, 1, 0));
        }
    }

    private void Show(Drawing drawing, EffectPaint paint, Vector3 place, float size, double after = 0, Vector3 velocity = default) => pool.Add(new Effect
    {
        Drawing = drawing,
        Paint = paint,
        Place = place,
        Velocity = velocity,
        Size = size,
        // Smoke, drips and splashes know where up is.
        Roll = drawing == Drawing.Spark || drawing == Drawing.Splat || drawing == Drawing.Firework || drawing == Drawing.Ring ? _random.NextSingle() * MathF.Tau : 0,
        Age = -after
    });

    private float Far(Vector3 place) => Vector3.Distance(place, pool.Eye);

    /// <summary>A little nearer to the viewer, or the thing that was hit would hide it.</summary>
    private Vector3 Before(Vector3 place, float metres)
    {
        var way = pool.Eye - place;
        return place + way * Math.Min(0.4f, metres / Math.Max(0.01f, way.Length()));
    }
}
