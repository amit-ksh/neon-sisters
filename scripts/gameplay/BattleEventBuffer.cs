using System;

namespace NeonSisters.Gameplay;

/// <summary>The events of the current step. A fixed array: when it is full, further events are dropped, never an exception.</summary>
public sealed class BattleEventBuffer
{
    public const int Capacity = 256;

    private readonly BattleEvent[] _events = new BattleEvent[Capacity];
    private int _count;

    public ReadOnlySpan<BattleEvent> Items => _events.AsSpan(0, _count);

    public void Add(in BattleEvent item)
    {
        if (_count < Capacity)
        {
            _events[_count++] = item;
        }
    }

    public void Clear() => _count = 0;
}
