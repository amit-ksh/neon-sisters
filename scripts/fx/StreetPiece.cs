namespace NeonSisters.Fx;

/// <summary>What a part of the street is painted with. Everything of one kind in a beat becomes one mesh.</summary>
public enum StreetPiece
{
    /// <summary>Broad strokes, no line.</summary>
    Ground,
    /// <summary>Broad strokes, a thin line.</summary>
    Building,
    /// <summary>Smaller strokes, a stronger line.</summary>
    Prop,
    /// <summary>Molten bronze that flows.</summary>
    Bronze,
    /// <summary>Windows and lamps in sodium light.</summary>
    Window,
    /// <summary>Mint tubes and sight glasses.</summary>
    Mint,
    /// <summary>Small lime signs.</summary>
    Lime,
    /// <summary>Cold and far: the moon.</summary>
    Moon
}
