using System.Collections.Generic;
using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>
/// Night Road with its three beats. The camera and the fight stay where they are; the road comes towards them on a rail
/// move, and light, fog and sky turn into those of the next beat on the way.
/// </summary>
public partial class StreetSet : Node3D
{
    private const int BeatCount = 3;

    /// <summary>The lamps of a beat are lit while it is nearer than this share of the way between two beats.</summary>
    private const float LampReach = 0.75f;

    /// <summary>From behind the roofs to its place.</summary>
    private const float MoonRise = 45f;

    private static readonly PaintScheme[] Schemes = [PaintSchemes.CanalRow, PaintSchemes.FoundryYard, PaintSchemes.BellGate];

    private readonly Node3D[] _beats = new Node3D[BeatCount];
    private readonly Node3D[] _lamps = new Node3D[BeatCount];
    private readonly List<OmniLight3D> _spareLamps = [];
    private BattleView? _battle;
    private PaintStage? _stage;
    private Node3D? _moon;
    private float _shown = -1;

    /// <summary>Beats that lie behind: 0 in the first one, 1.5 half-way from the second to the third.</summary>
    public float BeatsPassed => Mathf.Max(0, _shown);

    /// <summary>False leaves out the lamps the street can do without.</summary>
    public bool HasSpareLamps
    {
        set
        {
            foreach (var lamp in _spareLamps)
            {
                lamp.Visible = value;
            }
        }
    }

    public override void _Ready()
    {
        // After the fight, or the street would lag one frame behind the machines that stand on it.
        ProcessPriority = 1;
        _battle = GetNode<BattleView>("%BattleView");
        _stage = GetNode<PaintStage>("%PaintStage");
        for (var beat = 0; beat < BeatCount; beat++)
        {
            var site = StreetBuilder.Build(beat + 1);
            _beats[beat] = Build(site, $"Beat{beat + 1}");
            _beats[beat].Position = new Vector3(0, RoadRide.Climb(beat), -RoadRide.Metres(beat));
            AddChild(_beats[beat]);
            _lamps[beat] = new Node3D { Name = "Lamps" };
            _beats[beat].AddChild(_lamps[beat]);
            foreach (var lamp in site.Lamps)
            {
                AddLamp(_lamps[beat], lamp);
            }
        }

        var farCity = Build(StreetBuilder.FarCity(), "FarCity");
        farCity.TopLevel = true;
        AddChild(farCity);
        _moon = farCity.GetNode<Node3D>(nameof(StreetPiece.Moon));
        Show(0);
    }

    public override void _Process(double delta) => Show(_battle!.BeatsPassed);

    private void Show(float beatsPassed)
    {
        if (Mathf.IsEqualApprox(beatsPassed, _shown))
        {
            return;
        }

        _shown = beatsPassed;
        Position = new Vector3(0, -RoadRide.Climb(beatsPassed), RoadRide.Metres(beatsPassed));
        for (var beat = 0; beat < BeatCount; beat++)
        {
            // What lies behind the camera is not drawn. What lies ahead always is, as a shape in the fog: nothing pops up.
            _beats[beat].Visible = beat > beatsPassed - 1;
            _lamps[beat].Visible = Mathf.Abs(beat - beatsPassed) < LampReach;
        }

        // It belongs to the night of the last beat and rises on the way there.
        var night = Mathf.Max(0, beatsPassed - (BeatCount - 2));
        _moon!.Visible = night > 0;
        _moon.Position = Vector3.Down * (MoonRise * (1 - night));

        var from = Mathf.Min((int)beatsPassed, BeatCount - 1);
        var to = Mathf.Min(from + 1, BeatCount - 1);
        _stage!.Apply(Schemes[from].Toward(Schemes[to], beatsPassed - from));
    }

    private static Node3D Build(StreetSite site, string name)
    {
        var place = new Node3D { Name = name };
        foreach (var (piece, sketch) in site.Sketches)
        {
            var part = MeshKit.Instance(sketch.Wobble(0.018f), MaterialOf(piece), piece.ToString());
            part.CastShadow = piece is StreetPiece.Building or StreetPiece.Prop ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
            place.AddChild(part);
        }

        return place;
    }

    private void AddLamp(Node3D parent, StreetLamp lamp)
    {
        var light = new OmniLight3D
        {
            Position = lamp.Place.ToGodot(),
            LightColor = new Color(lamp.Hex),
            LightEnergy = lamp.Energy,
            OmniRange = lamp.Range,
            LightSpecular = 0
        };
        parent.AddChild(light);
        if (lamp.IsSpare)
        {
            _spareLamps.Add(light);
        }
    }

    private static ShaderMaterial MaterialOf(StreetPiece piece) => piece switch
    {
        StreetPiece.Ground => PaintMaterials.World(),
        StreetPiece.Building => PaintMaterials.World(3.5f),
        StreetPiece.Prop => PaintMaterials.World(5f, 2.6f),
        StreetPiece.Bronze => PaintMaterials.Neon(new Color("ffe0a0"), new Color("f0a038"), 1.15f, 0.2f),
        StreetPiece.Window => PaintMaterials.Neon(new Color("ffd08a"), new Color("ff9a3c"), 1.0f),
        StreetPiece.Mint => PaintMaterials.Neon(new Color("c4f5e2"), new Color("8fe3c7"), 1.1f),
        StreetPiece.Lime => PaintMaterials.Neon(new Color("faffe0"), new Color("b7f03a"), 1.6f),
        _ => PaintMaterials.Neon(new Color("e8f0ee"), new Color("a8c8d8"), 0.95f)
    };
}
