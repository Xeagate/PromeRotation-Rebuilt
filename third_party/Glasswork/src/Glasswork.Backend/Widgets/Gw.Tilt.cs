using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Effects;

namespace Glasswork.Backend;

public static partial class Gw
{
    private static readonly TiltLayers TiltMarks = new();
    private static OpenTilt openTilt;

    internal static bool IsTiltOpen => openTilt.IsOpen && openTilt.Frame == Frame.FrameIndex;

    /// <summary>
    /// Opens a tilt: an ImGui group whose drawing turns toward the pointer while it hovers the group, lifts by the
    /// spec's scale and, with a <see cref="TiltSpec.Sheen"/>, catches a soft highlight under the pointer, then springs
    /// back on the Look's <c>Spring</c> when the pointer leaves. Draw the element after this call, float what follows
    /// above it with <see cref="TiltLayer"/>, and close it with <see cref="EndTilt"/>; the motion is kept by
    /// <paramref name="id"/> in the current id scope. Hit testing stays ImGui's, on the untilted rects. Glass drawn
    /// inside follows the tilt's offset and scale but not its skew, so keep <see cref="TiltSpec.MaxDegrees"/> small
    /// over glass. Content in a child window does not tilt, and tilts do not nest: a second <see cref="BeginTilt"/>
    /// before <see cref="EndTilt"/> throws. Under the Look's <c>ReduceMotion</c> nothing turns, lifts or shines, and
    /// under <c>IncreaseContrast</c> the sheen is left out.
    /// </summary>
    /// <exception cref="InvalidOperationException">A tilt is already open in this frame.</exception>
    public static void BeginTilt(ImU8String id, in TiltSpec spec = default)
    {
        var frame = Frame.FrameIndex;
        if (IsTiltOpen)
        {
            throw new InvalidOperationException("Gw.BeginTilt cannot nest: close the open tilt with Gw.EndTilt before opening another.");
        }

        openTilt.Glass?.EndTiltCapture();
        var drawList = ImGui.GetWindowDrawList();
        var itemId = ImGui.GetID(id);
        ref var motion = ref MotionFor(itemId);
        var moving = TiltMotion.IsMoving(in motion);
        var glass = moving ? Frame.Glass : null;
        glass?.BeginTiltCapture();
        openTilt = new OpenTilt(itemId, drawList, spec.WithDefaults(), frame, glass, moving);
        TiltMarks.Clear();
        TiltMarks.Add(drawList.VtxBuffer.Size, 0, 0f);
        ImGui.BeginGroup();
    }

    /// <summary>
    /// Inside a tilt: what is drawn after this call, up to the next <see cref="TiltLayer"/> or <see cref="EndTilt"/>,
    /// sits at <paramref name="depth"/> above the element (0 is the element itself, 1 a layer floating
    /// <see cref="TiltSpec.Parallax"/> units clear of it), so it shifts against the turn in parallax.
    /// </summary>
    /// <exception cref="InvalidOperationException">No tilt is open in this frame.</exception>
    public static void TiltLayer(float depth)
    {
        EnsureTiltOpen("Gw.TiltLayer");
        TiltMarks.Add(openTilt.DrawList.VtxBuffer.Size, openTilt.Glass?.TiltCaptureCount ?? 0, float.IsFinite(depth) ? depth : 0f);
    }

    /// <summary>Closes the tilt: ends the group, springs the turn toward the pointer or back to rest, and moves everything drawn since <see cref="BeginTilt"/> with it.</summary>
    /// <exception cref="InvalidOperationException">No tilt is open in this frame, or the current window is not the one that opened it.</exception>
    public static void EndTilt()
    {
        EnsureTiltOpen("Gw.EndTilt");
        var tilt = openTilt;
        openTilt = default;
        if (ImGui.GetWindowDrawList() != tilt.DrawList)
        {
            tilt.Glass?.EndTiltCapture();
            throw new InvalidOperationException("Gw.EndTilt must close the tilt in the window that opened it.");
        }

        ImGui.EndGroup();
        var rect = new Rect(ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        var hovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
        try
        {
            SettleTilt(in tilt, rect, hovered);
        }
        finally
        {
            tilt.Glass?.EndTiltCapture();
        }
    }

    private static void EnsureTiltOpen(string caller)
    {
        if (IsTiltOpen)
        {
            return;
        }

        throw new InvalidOperationException($"{caller} needs a Gw.BeginTilt open in this frame.");
    }

    // A tilt that rested when it opened leaves this frame's drawing where it is and starts turning on the next, so the
    // glass it records is always collected before its vertices move.
    private static void SettleTilt(in OpenTilt tilt, Rect rect, bool hovered)
    {
        var look = Frame.Look;
        var spec = tilt.Spec;
        var reduceMotion = look.ReduceMotion;
        var engaged = hovered && !reduceMotion && !rect.IsEmpty;
        ref var motion = ref MotionFor(tilt.Id);
        if (!tilt.Moving)
        {
            TiltMotion.Wake(ref motion, engaged, look.Spring);
            return;
        }

        var target = engaged ? TiltMath.Angles(rect, ImGui.GetIO().MousePos, spec.MaxDegrees) : Vector2.Zero;
        TiltMotion.Follow(ref motion, target, engaged, look.Spring, Frame.DeltaSeconds, reduceMotion);
        var angles = TiltMotion.Angles(in motion);
        var lift = TiltMotion.Lift(in motion, spec.Lift);
        if (TiltWarp.Rests(angles, lift))
        {
            return;
        }

        var drawList = tilt.DrawList;
        var vertexCount = drawList.VtxBuffer.Size;
        var glassCount = tilt.Glass?.TiltCaptureCount ?? 0;
        var parallax = Px(spec.Parallax);
        for (var layer = 0; layer < TiltMarks.Count; layer++)
        {
            var warp = TiltWarp.For(rect, angles, lift, TiltMarks.Depth(layer), parallax);
            warp.Apply(drawList, TiltMarks.VertexStart(layer), TiltMarks.VertexEnd(layer, vertexCount));
            tilt.Glass?.WarpTiltCaptures(TiltMarks.GlassStart(layer), TiltMarks.GlassEnd(layer, glassCount), in warp);
        }

        if (spec.Sheen > 0f && !look.IncreaseContrast)
        {
            var surface = TiltWarp.For(rect, angles, lift, 0f, parallax);
            TiltSheen.Draw(drawList, rect, TiltMath.Focus(rect, angles, spec.MaxDegrees), spec.Sheen * TiltMotion.Hover(in motion), Px(look.RadiusLarge), in surface);
        }
    }

    private readonly struct OpenTilt
    {
        public OpenTilt(uint id, ImDrawListPtr drawList, TiltSpec spec, int frame, GlassLayer? glass, bool moving)
        {
            Id = id;
            DrawList = drawList;
            Spec = spec;
            Frame = frame;
            Glass = glass;
            Moving = moving;
            IsOpen = true;
        }

        public uint Id { get; }

        public ImDrawListPtr DrawList { get; }

        public TiltSpec Spec { get; }

        public int Frame { get; }

        public GlassLayer? Glass { get; }

        public bool Moving { get; }

        public bool IsOpen { get; }
    }
}
