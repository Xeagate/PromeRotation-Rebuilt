namespace Glasswork.Effects;

/// <summary>
/// The shape a snow crystal grows into, from the classic morphology diagram: the temperature picks plates or columns,
/// and the excess of vapour picks how far a plate branches. <see cref="SnowCrystal.HabitFor"/> maps a temperature and
/// a supersaturation to one of these.
/// </summary>
public enum SnowCrystalHabit : byte
{
    /// <summary>A stellar dendrite: six arms with side branches, the fern-like flake of a cold, wet sky (around -15 °C).</summary>
    Dendrite = 0,

    /// <summary>A sectored plate: a hexagonal plate with ridges along its six spokes, grown where vapour is scarcer.</summary>
    SectoredPlate = 1,

    /// <summary>A needle: a long, thin hollow column, grown near -5 °C.</summary>
    Needle = 2,

    /// <summary>A capped column: a short hexagonal column with a plate at each end, grown cold and then carried into plate weather.</summary>
    CappedColumn = 3,
}
