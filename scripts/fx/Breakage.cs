using System.Numerics;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>What breaks into which lumps (docs/ART_STYLE.md section 6): five to seven for a machine, more for the boss.</summary>
public static class Breakage
{
    /// <summary>His head is at the place of the event, his belly this far below.</summary>
    private const float BellyBelow = 2f;

    private static readonly Vector3 Glass = Colour(0x9fd04a);
    private static readonly Vector3 Clock = Colour(0xe9dcb8);
    private static readonly Vector3 Rust = Colour(0xa4502e);
    private static readonly Vector3 Zinc = Colour(0x9aa7a6);
    private static readonly Vector3 Brass = Colour(0xc2913f);

    /// <summary>Breaks what this event destroys, if it destroys anything.</summary>
    public static void Note(in BattleEvent item, ScrapPile scrap)
    {
        switch (item.Kind)
        {
            case BattleEventKind.EnemyKilled:
                var isBig = item.EnemyKind == EnemyKind.Boilerback;
                scrap.Break(item.Position, isBig ? 7 : 6, ColourOf(item.EnemyKind), 4, isBig ? 1.7f : 1f);
                break;
            case BattleEventKind.CarboyBurst:
                scrap.Break(item.Position, 6, Glass, 5, 0.7f);
                break;
            case BattleEventKind.ForemanDefeated:
                scrap.Break(item.Position + new Vector3(0, 0, 1), 16, Clock, 6.5f, 1.8f);
                scrap.Break(item.Position - new Vector3(0, BellyBelow, 0), 12, Rust, 5.5f, 2);
                break;
        }
    }

    private static Vector3 ColourOf(EnemyKind kind) => kind switch
    {
        EnemyKind.Clatterpail => Zinc,
        EnemyKind.Lamplugger => Brass,
        EnemyKind.Carboy => Glass,
        _ => Rust
    };

    private static Vector3 Colour(int hex) => new Vector3(hex >> 16, hex >> 8 & 255, hex & 255) / 255f;
}
