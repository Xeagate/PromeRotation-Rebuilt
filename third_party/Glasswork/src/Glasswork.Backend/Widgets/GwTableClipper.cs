namespace Glasswork.Backend;

/// <summary>
/// Virtualisation for a <see cref="Gw.BeginTable"/> table: wraps ImGui's list clipper at the Look's row height, so only
/// the rows in view are declared while the scroll range still covers every row. Keep it in a local and step it to the
/// end; it allocates nothing.
/// <code>
/// var clipper = new GwTableClipper(rows.Length);
/// while (clipper.Step(out var first, out var last))
/// {
///     for (var row = first; row &lt; last; row++) { Gw.TableRow(row); ... }
/// }
/// </code>
/// </summary>
public ref struct GwTableClipper
{
    private readonly int rowCount;
    private readonly float rowHeight;
    private ImGuiClipperSource source;
    private TableClipperPhase phase;

    /// <summary>A clipper over <paramref name="rowCount"/> rows of the current Look's row height at the frame's scale.</summary>
    public GwTableClipper(int rowCount)
    {
        this.rowCount = rowCount;
        rowHeight = Gw.Px(Frame.Look.RowHeight);
        source = default;
        phase = TableClipperPhase.Waiting;
    }

    /// <summary>
    /// The next range of rows to declare, from <paramref name="firstRow"/> up to but not including
    /// <paramref name="lastRowExclusive"/>; false once every visible row was handed out, when the clipper has moved the
    /// cursor past the last row.
    /// </summary>
    public bool Step(out int firstRow, out int lastRowExclusive)
    {
        Gw.EndCurrentTableRow();
        return TableClipping.Step(ref source, ref phase, rowCount, rowHeight, out firstRow, out lastRowExclusive);
    }
}
