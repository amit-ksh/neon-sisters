using System;
using System.Text.Json;
using Godot;
using NeonSisters.Audio;
using NeonSisters.Fx;
using NeonSisters.Gameplay;

namespace NeonSisters.Core;

/// <summary>Adds the game to the state log (--state-log): the screen, the fight, its events, and where every enemy is on the screen.</summary>
public partial class GameTelemetry : Node
{
    private StateLogger? _log;
    private GameRoot? _root;
    private BattleView? _view;
    private ShakyCamera? _camera;
    private AudioDirector? _audio;

    public override void _Ready()
    {
        var log = GetNode<StateLogger>("/root/Telemetry");
        if (!log.IsActive)
        {
            return;
        }

        _log = log;
        _root = GetParent<GameRoot>();
        _view = GetNode<BattleView>("%BattleView");
        _camera = GetNode<ShakyCamera>("%Camera");
        _log.Sampling += WriteState;
        _view.EventRaised += WriteEvent;
        _audio = GetNode<AudioDirector>("%AudioDirector");
        _audio.Played += WriteSound;
    }

    public override void _ExitTree()
    {
        if (_log != null && _view != null)
        {
            _log.Sampling -= WriteState;
            _view.EventRaised -= WriteEvent;
        }

        if (_audio != null)
        {
            _audio.Played -= WriteSound;
        }
    }

    private void WriteSound(string name) => _log!.Write("sound", json => json.WriteString("name", name));

    private void WriteState(Utf8JsonWriter json)
    {
        json.WriteString("screen", _root!.State.ToString());
        if (_root.State == FlowState.Tutorial)
        {
            json.WriteString("picture", _root.Tutorial.Picture.ToString());
            json.WriteBoolean("solved", _root.Tutorial.IsSolved);
        }

        if (_root.State == FlowState.Initials)
        {
            json.WriteString("letters", _root.Initials.Letters);
        }

        json.WriteNumber("sessions", _root.Log.Sessions.Count);
        json.WriteBoolean("muted", AudioDirector.IsMuted);
        if (_view?.Battle is not { } battle)
        {
            return;
        }

        json.WriteStartObject("battle");
        json.WriteString("sister", battle.Sister.Id.ToString());
        json.WriteNumber("elapsed", Math.Round(battle.Elapsed, 2));
        json.WriteNumber("beat", battle.Beat);
        json.WriteBoolean("rail", battle.IsOnRail);
        json.WriteBoolean("paused", _view.IsPaused);
        json.WriteString("outcome", battle.Outcome.ToString());
        json.WriteNumber("score", battle.Score.Score);
        json.WriteNumber("combo", battle.Score.Combo);
        json.WriteNumber("multiplier", battle.Score.Multiplier);
        json.WriteNumber("kills", battle.Score.Kills);
        json.WriteNumber("pips", battle.Vitals.Pips);
        json.WriteNumber("guard", battle.Guard.Charges);
        json.WriteBoolean("guardUp", battle.Guard.IsUp);
        json.WriteNumber("clapper", Math.Round(battle.Clapper.Charge, 1));
        json.WriteNumber("ultimateLeft", Math.Round(battle.UltimateLeft, 2));
        if (battle.Foreman.State != ForemanState.Away)
        {
            WriteForeman(json, battle.Foreman);
        }

        json.WriteStartArray("enemies");
        foreach (var enemy in battle.Enemies)
        {
            if (enemy.IsActive)
            {
                WriteEnemy(json, enemy);
            }
        }

        json.WriteEndArray();
        json.WriteStartArray("slag");
        foreach (var slag in battle.Projectiles)
        {
            if (slag.IsIncoming)
            {
                WriteSlag(json, slag);
            }
        }

        json.WriteEndArray();
        json.WriteEndObject();
    }

    private Vector2 OnScreen(System.Numerics.Vector3 place) =>
        _camera!.PointOf(_view!.GlobalTransform * place.ToGodot()) / GetViewport().GetVisibleRect().Size;

    private void WriteForeman(Utf8JsonWriter json, Foreman foreman)
    {
        json.WriteStartObject("foreman");
        json.WriteString("state", foreman.State.ToString());
        json.WriteString("attack", foreman.Attack.ToString());
        json.WriteNumber("shift", foreman.Shift);
        json.WriteNumber("health", Math.Round(foreman.Health, 1));
        json.WriteNumber("door", Math.Round(foreman.DoorArmour, 1));
        foreach (var part in Enum.GetValues<ForemanPart>())
        {
            var screen = OnScreen(foreman.PlaceOf(part));
            json.WriteStartObject(part.ToString());
            json.WriteBoolean("open", foreman.CanBeHit(part));
            json.WriteNumber("x", Math.Round(screen.X, 4));
            json.WriteNumber("y", Math.Round(screen.Y, 4));
            json.WriteEndObject();
        }

        json.WriteEndObject();
    }

    private void WriteSlag(Utf8JsonWriter json, Projectile slag)
    {
        var screen = OnScreen(slag.Position);
        json.WriteStartObject();
        json.WriteNumber("x", Math.Round(screen.X, 4));
        json.WriteNumber("y", Math.Round(screen.Y, 4));
        json.WriteNumber("progress", Math.Round(slag.Progress, 2));
        json.WriteEndObject();
    }

    private void WriteEnemy(Utf8JsonWriter json, Enemy enemy)
    {
        var screen = OnScreen(enemy.Position);
        json.WriteStartObject();
        json.WriteString("kind", enemy.Kind.ToString());
        json.WriteString("state", enemy.State.ToString());
        json.WriteNumber("x", Math.Round(screen.X, 4));
        json.WriteNumber("y", Math.Round(screen.Y, 4));
        json.WriteNumber("distance", Math.Round(enemy.Distance, 2));
        json.WriteEndObject();
    }

    private void WriteEvent(BattleEvent item) => _log!.Write("event", json =>
    {
        json.WriteString("kind", item.Kind.ToString());
        json.WriteNumber("value", Math.Round(item.Value, 3));
        if (item.EnemySlot >= 0)
        {
            json.WriteString("enemy", item.EnemyKind.ToString());
            json.WriteNumber("slot", item.EnemySlot);
        }
    });
}
