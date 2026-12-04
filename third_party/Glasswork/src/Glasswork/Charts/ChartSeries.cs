using System;

namespace Glasswork.Charts;

/// <summary>
/// One series of a chart: a value per category, a label for the legend and the hover card, and an optional colour.
/// The values stay the caller's; a chart reads them every frame and keeps only what it last showed. A value that is
/// not finite (NaN or an infinity) is a gap: it is never drawn and never widens the value axis.
/// </summary>
/// <param name="Values">The value of each category, in category order.</param>
/// <param name="Label">The series' name in the legend and the hover card.</param>
/// <param name="Color">The series' colour; null takes the next colour of <see cref="ChartPalette"/> for its position.</param>
public readonly record struct ChartSeries(ReadOnlyMemory<float> Values, string Label, Color? Color = null);
