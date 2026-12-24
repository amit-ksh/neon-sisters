using System;
using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.Core;

/// <summary>Root of the game. Until the flow of build step 3 it starts a fight at once, and the next one after a short pause.</summary>
public partial class GameRoot : Node
{
    private const double PauseAfterFight = 4.0;

    private BattleView? _battle;
    private double _untilNextFight;

    public override void _Ready() => _battle = GetNode<BattleView>("%BattleView");

    public override void _Process(double delta)
    {
        if (_battle!.Battle is { Outcome: SessionOutcome.Running })
        {
            _untilNextFight = PauseAfterFight;
            return;
        }

        _untilNextFight -= delta;
        if (_untilNextFight <= 0)
        {
            var sister = Enum.TryParse<SisterId>(Launch.Options.Sister, ignoreCase: true, out var chosen) ? chosen : SisterId.Tansy;
            _battle.Begin(sister, Launch.Options.Seed ?? System.Environment.TickCount);
        }
    }
}
