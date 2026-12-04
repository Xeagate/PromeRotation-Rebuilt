using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend.Effects;
using Glasswork.Effects;

namespace Glasswork.Backend;

public static partial class Gw
{
    private const float WinterFadeSeconds = 0.2f;
    private const float FrostMeltSeconds = 0.6f;
    private const float FrostWipeRate = 14f;
    private const float FrostRebuildShare = 0.25f;
    private const float DefaultFrostCell = 8f;
    private const float DefaultWipeRadius = 28f;
    private const float DefaultReach = 0.6f;
    private const float DefaultGrowSeconds = 1.2f;
    private const float DefaultFillSeconds = 90f;
    private const int FireworksCapacity = 2048;

    private static readonly WinterStates<SnowState> SnowStates = new();
    private static readonly WinterStates<LedgeState> LedgeStates = new();
    private static readonly WinterStates<FrostState> FrostStates = new();
    private static readonly WinterStates<FireworksState> FireworksStates = new();
    private static int winterSweptFrame = int.MinValue;
    private static ImDrawListPtr additiveDrawList;
    private static int additiveFrame = int.MinValue;
    private static bool additiveOpen;

    /// <summary>
    /// Snow falling through <paramref name="area"/> (screen pixels) from a field kept under <paramref name="id"/>: its far
    /// and mid flakes drawn now on the window's draw list, behind what the window draws next. Call
    /// <see cref="SnowFront"/> with the same id after the content for the near bokeh. The field is made on first use,
    /// sized for the area at amount 1 and seeded by the id, scattered as if it had been snowing, then stepped once a
    /// frame by <see cref="Frame.DeltaSeconds"/> in <see cref="Weather.Wind"/>, at the spec's amount times
    /// <see cref="Weather.Intensity"/>. Flakes live in the area's coordinates, so they move with it, and are not clipped
    /// to it (push a clip rect for that). Under reduced motion the snow holds still and fades out; under increased
    /// contrast it is not drawn. Crystals need the frame's glass layer (<see cref="GlassLayer.WinterAtlas"/>); without
    /// it the flakes are soft dots.
    /// </summary>
    public static void Snow(ImU8String id, Rect area, in SnowSpec spec)
    {
        var key = ImGui.GetID(id);
        var look = Frame.Look;
        var frame = Frame.FrameIndex;
        SweepWinter(frame);
        Weather.Advance(frame, look.ReduceMotion ? 0f : Frame.DeltaSeconds);
        var scale = Frame.Scale;
        var needed = SnowField.CapacityFor(area.Size, in spec, scale);
        var state = SnowStates.Touch(key, frame) ?? SnowStates.Add(key, frame, new SnowState());
        if (state.Field is null || state.Field.Capacity < needed)
        {
            state.Field = new SnowField(needed, key);
        }

        state.Spec = spec with { Amount = spec.Amount * Weather.Intensity };
        state.Area = area;
        if (state.SteppedFrame != frame)
        {
            state.SteppedFrame = frame;
            if (look.ReduceMotion)
            {
                state.Opacity = MathF.Max(state.Opacity - Frame.DeltaSeconds / WinterFadeSeconds, 0f);
            }
            else
            {
                state.Opacity = 1f;
                state.Field.Update(in state.Spec, area.Size, Weather.Wind.Velocity, Frame.DeltaSeconds, scale);
            }
        }

        if (look.IncreaseContrast)
        {
            return;
        }

        Paint.Snow(ImGui.GetWindowDrawList(), state.Field, area.Min, in state.Spec, Frame.Glass, state.Opacity);
    }

    /// <summary>
    /// The near layer of the snow drawn under <paramref name="id"/> this frame: large soft bokeh discs, drawn now on the
    /// window's draw list in front of what the window drew since <see cref="Snow"/>. Nothing happens for an id no snow
    /// was drawn under; under increased contrast or reduced transparency the bokeh is not drawn.
    /// </summary>
    public static void SnowFront(ImU8String id)
    {
        var key = ImGui.GetID(id);
        var look = Frame.Look;
        var state = SnowStates.Find(key);
        if (state?.Field is null || state.SteppedFrame != Frame.FrameIndex || look.IncreaseContrast || look.ReduceTransparency)
        {
            return;
        }

        Paint.Bokeh(ImGui.GetWindowDrawList(), state.Field, state.Area.Min, in state.Spec, Frame.Glass, state.Opacity);
    }

    /// <summary>
    /// Snow piling up on the tops of <paramref name="ledges"/> (screen pixels; icons, cards, a dock), kept under
    /// <paramref name="id"/> by index: each fills from bare to full in about <paramref name="fillSeconds"/> at its own
    /// pace (times <see cref="Weather.Intensity"/>), and shakes off in clumps when the pointer comes onto it (with
    /// <paramref name="shakeOnHover"/>) or clicks it. <paramref name="rounding"/> is the ledges' corner radius in logical
    /// units, which keeps the caps off the curve, and <paramref name="startDepth"/> how deep the caps are when the set
    /// is first made, each ledge at its own share of it (the season already under way). Drawn now on the window's draw
    /// list, so call it after the ledges themselves. Returns the ledge shaken this frame, or -1, for a sound or a reaction. Under reduced motion the caps
    /// hold, and a shake clears a cap without clumps; under increased contrast the caps are not drawn.
    /// </summary>
    public static int SnowLedges(ImU8String id, ReadOnlySpan<Rect> ledges, float rounding = 0f, float fillSeconds = DefaultFillSeconds, bool shakeOnHover = true, float startDepth = 0f)
    {
        var key = ImGui.GetID(id);
        var look = Frame.Look;
        var frame = Frame.FrameIndex;
        SweepWinter(frame);
        var scale = Frame.Scale;
        var state = LedgeStates.Touch(key, frame) ?? LedgeStates.Add(key, frame, new LedgeState());
        var fresh = state.Ledges is null || state.Ledges.Capacity < ledges.Length;
        if (fresh)
        {
            state.Ledges = new SnowLedges(Math.Max(ledges.Length, 8), key);
        }

        var set = state.Ledges!;
        set.Place(ledges, scale);
        if (fresh && startDepth > 0f)
        {
            set.Accumulate(1f, startDepth);
        }

        var shaken = -1;
        if (state.SteppedFrame != frame)
        {
            state.SteppedFrame = frame;
            shaken = StepLedges(state, set, look.ReduceMotion, fillSeconds, shakeOnHover);
        }

        if (!look.IncreaseContrast)
        {
            Paint.SnowLedges(ImGui.GetWindowDrawList(), set, Px(rounding) * 0.25f, look.ReduceMotion ? 0.0 : Frame.Time, scale, frame);
        }

        return shaken;
    }

    /// <summary>
    /// Frost on <paramref name="area"/> (screen pixels) kept under <paramref name="id"/>: it creeps in from the edges
    /// along fern-like paths, wipes off under the pointer while the pointer is over the area and the window, and grows
    /// back from the rim of the wipe. Drawn now on the window's draw list, so call it after what it frosts over. Frost
    /// is a layer people must be able to turn off: pass the app's switch as <paramref name="enabled"/>, and when it goes
    /// off the frost melts away over a little over half a second and costs nothing after. The field is made once per
    /// size (again when the area changes by a quarter), seeded by the id. Under reduced motion it neither creeps nor
    /// grows back; under increased contrast or reduced transparency it is not drawn.
    /// </summary>
    public static void Frost(ImU8String id, Rect area, in FrostSpec spec, bool enabled = true)
    {
        var key = ImGui.GetID(id);
        var look = Frame.Look;
        var frame = Frame.FrameIndex;
        SweepWinter(frame);
        var state = FrostStates.Touch(key, frame);
        if (state is null)
        {
            if (!enabled || area.IsEmpty)
            {
                return;
            }

            state = FrostStates.Add(key, frame, new FrostState());
        }

        var scale = Frame.Scale;
        if (state.Field is null || Resized(state.Field.Size, area.Size))
        {
            var fresh = state.Field is null;
            state.Field = new FrostField(Vector2.Max(area.Size, Vector2.One), (spec.CellSize > 0f ? spec.CellSize : DefaultFrostCell) * scale, key);
            if (fresh && spec.InitialCover > 0f)
            {
                state.Field.Fill(spec.Reach > 0f ? spec.Reach : DefaultReach, spec.InitialCover);
            }
        }

        var field = state.Field;
        if (state.SteppedFrame != frame)
        {
            state.SteppedFrame = frame;
            StepFrost(field, in spec, area, enabled, look.ReduceMotion, scale);
        }

        if (look.IncreaseContrast || look.ReduceTransparency)
        {
            return;
        }

        Paint.Frost(ImGui.GetWindowDrawList(), field, area, in spec);
    }

    /// <summary>
    /// A strand of lights from <paramref name="start"/> to <paramref name="end"/> (screen pixels), drawn now on the
    /// window's draw list: it swings with <see cref="Weather.Wind"/> and its bulbs shine in the spec's mode on
    /// <see cref="Frame.Time"/>, their glows added to what is behind on a dark Look and blended on a light one. Under
    /// reduced motion the strand hangs still and every bulb burns steady; under increased contrast the glows are left
    /// out and the bulbs stay.
    /// </summary>
    public static void LightString(Vector2 start, Vector2 end, in LightStringSpec spec)
    {
        var look = Frame.Look;
        Weather.Advance(Frame.FrameIndex, look.ReduceMotion ? 0f : Frame.DeltaSeconds);
        var still = look.ReduceMotion;
        var lean = still ? 0f : Weather.Wind.Sway(start.X * 0.013f + start.Y * 0.007f);
        var shown = still ? spec with { Mode = LightMode.Steady } : spec;
        if (look.IncreaseContrast)
        {
            shown.Glow = -1f;
        }

        Paint.LightString(ImGui.GetWindowDrawList(), start, end, in shown, lean, still ? 0.0 : Frame.Time, Frame.Scale, Frame.Glass, LightsBlend(look));
    }

    /// <summary>
    /// Aurora curtains over <paramref name="area"/> (screen pixels), drawn now on the window's draw list over whatever is
    /// behind them, folding and shimmering on <see cref="Frame.Time"/>. Under reduced motion they hold their first
    /// frame; under increased contrast they are not drawn.
    /// </summary>
    public static void Aurora(Rect area, in AuroraSpec spec)
    {
        var look = Frame.Look;
        if (look.IncreaseContrast)
        {
            return;
        }

        Paint.Aurora(ImGui.GetWindowDrawList(), area, in spec, look.ReduceMotion ? 0.0 : Frame.Time, Frame.Glass, LightsBlend(look));
    }

    /// <summary>
    /// A fireworks show over <paramref name="area"/> (screen pixels) kept under <paramref name="id"/>, stepped once a
    /// frame and drawn now on the window's draw list: about <paramref name="perSecond"/> shells launch a second from the
    /// area's bottom (0 launches none), and the returned show takes your own <see cref="Glasswork.Effects.Fireworks.Launch"/>
    /// and <see cref="Glasswork.Effects.Fireworks.Burst"/> calls, in pixels from the area's top left. Under reduced
    /// motion nothing launches and what is in the sky fades out.
    /// </summary>
    public static Fireworks Fireworks(ImU8String id, Rect area, float perSecond = 0f)
    {
        var key = ImGui.GetID(id);
        var look = Frame.Look;
        var frame = Frame.FrameIndex;
        SweepWinter(frame);
        var state = FireworksStates.Touch(key, frame) ?? FireworksStates.Add(key, frame, new FireworksState());
        var show = state.Show ??= new Fireworks(FireworksCapacity, key) { ShowColors = WinterPresets.FireworkColors(look) };
        if (state.SteppedFrame != frame)
        {
            state.SteppedFrame = frame;
            if (look.ReduceMotion)
            {
                state.Opacity = MathF.Max(state.Opacity - Frame.DeltaSeconds / WinterFadeSeconds, 0f);
                if (state.Opacity <= 0f)
                {
                    show.Clear();
                }
            }
            else
            {
                state.Opacity = 1f;
                show.Show(new Rect(Vector2.Zero, area.Size), Frame.DeltaSeconds, perSecond, Frame.Scale);
                show.Update(Frame.DeltaSeconds);
            }
        }

        Paint.Fireworks(ImGui.GetWindowDrawList(), show, area.Min, Frame.Glass, frame, LightsBlend(look), state.Opacity);
        return show;
    }

    /// <summary>
    /// A line of text with a glint, for a wordmark: measured, reserved and drawn as <see cref="Text"/> draws it, in
    /// frosted ice or gold foil, a bright band sweeping across it every four and a half seconds of
    /// <see cref="Frame.Time"/> and star glints twinkling over it. Under reduced motion it is the ink alone; under
    /// increased contrast it is plain text in the Look's <c>Label</c>.
    /// </summary>
    public static void GlintText(ImU8String text, GlintStyle style = GlintStyle.Frost, TextRole role = TextRole.LargeTitle)
    {
        var look = Frame.Look;
        Span<char> stack = stackalloc char[ContentChars.StackLength];
        using var chars = new ContentChars(text.Span, stack);
        text.Recycle();
        var size = TextPaint.Measure(chars.Span, role, look, Frame.Scale);
        var origin = ImGui.GetCursorScreenPos();
        var visible = ImGui.IsRectVisible(size);
        ImGui.Dummy(size);
        if (!visible)
        {
            return;
        }

        var drawList = ImGui.GetWindowDrawList();
        if (look.IncreaseContrast)
        {
            TextPaint.Draw(drawList, origin, chars.Span, role, look.Label, look, Frame.Scale);
        }
        else
        {
            Paint.GlintText(drawList, origin, chars.Span, role, style, look, Frame.Scale, Frame.Time, !look.ReduceMotion);
        }

        Inspected(nameof(GlintText));
    }

    /// <summary>
    /// Starts additive light in the current window's draw list through the frame's glass layer: what is drawn until
    /// <see cref="EndAdditive"/> adds to what is behind it. Returns false, and changes nothing, without a layer that
    /// records it, on a light Look (where added light vanishes into the background) or under increased contrast; draw
    /// with plain alpha then. Pairs do not nest; a pair left open is forgotten on the next frame.
    /// </summary>
    public static bool BeginAdditive()
    {
        var look = Frame.Look;
        var glass = Frame.Glass;
        if (additiveOpen && additiveFrame != Frame.FrameIndex)
        {
            additiveOpen = false;
        }

        if (additiveOpen || glass is null || look.IsLight || look.IncreaseContrast)
        {
            return false;
        }

        var drawList = ImGui.GetWindowDrawList();
        if (!glass.BeginAdditive(drawList))
        {
            return false;
        }

        additiveDrawList = drawList;
        additiveFrame = Frame.FrameIndex;
        additiveOpen = true;
        return true;
    }

    /// <summary>Ends the additive light <see cref="BeginAdditive"/> started, when it returned true; otherwise does nothing.</summary>
    public static void EndAdditive()
    {
        if (!additiveOpen)
        {
            return;
        }

        additiveOpen = false;
        Frame.Glass?.EndAdditive(additiveDrawList);
    }

    private static LightBlend LightsBlend(Look look) => look.IsLight ? LightBlend.Alpha : LightBlend.Additive;

    private static bool Resized(Vector2 built, Vector2 now) =>
        MathF.Abs(now.X - built.X) > built.X * FrostRebuildShare || MathF.Abs(now.Y - built.Y) > built.Y * FrostRebuildShare;

    private static int StepLedges(LedgeState state, SnowLedges set, bool reduceMotion, float fillSeconds, bool shakeOnHover)
    {
        if (!reduceMotion)
        {
            set.Accumulate(Frame.DeltaSeconds, Weather.Intensity / MathF.Max(fillSeconds, 0.01f));
            set.Update(Frame.DeltaSeconds);
        }

        var pointer = ImGui.GetMousePos();
        var hovered = ImGui.IsWindowHovered() ? set.HitTest(pointer) : -1;
        var entered = hovered >= 0 && hovered != state.Hovered;
        state.Hovered = hovered;
        if (hovered < 0 || !((entered && shakeOnHover) || ImGui.IsMouseClicked(ImGuiMouseButton.Left)))
        {
            return -1;
        }

        return set.Shake(hovered, !reduceMotion) > 0f ? hovered : -1;
    }

    private static void StepFrost(FrostField field, in FrostSpec spec, Rect area, bool enabled, bool reduceMotion, float scale)
    {
        var step = Frame.DeltaSeconds;
        if (!enabled)
        {
            field.Melt(step, FrostMeltSeconds);
            return;
        }

        if (!reduceMotion)
        {
            field.Grow(step, spec.GrowSeconds > 0f ? spec.GrowSeconds : DefaultGrowSeconds, spec.Reach > 0f ? spec.Reach : DefaultReach);
        }

        var pointer = ImGui.GetMousePos();
        if (!ImGui.IsWindowHovered() || !area.Contains(pointer))
        {
            return;
        }

        var toField = field.Size / Vector2.Max(area.Size, Vector2.One);
        var radius = (spec.WipeRadius > 0f ? spec.WipeRadius : DefaultWipeRadius) * scale * toField.X;
        field.Wipe((pointer - area.Min) * toField, radius, 1f - MathF.Exp(-FrostWipeRate * step));
    }

    private static void SweepWinter(int frame)
    {
        if (frame == winterSweptFrame)
        {
            return;
        }

        winterSweptFrame = frame;
        SnowStates.Sweep(frame, WidgetStore.DefaultKeepFrames);
        LedgeStates.Sweep(frame, WidgetStore.DefaultKeepFrames);
        FrostStates.Sweep(frame, WidgetStore.DefaultKeepFrames);
        FireworksStates.Sweep(frame, WidgetStore.DefaultKeepFrames);
    }
}
