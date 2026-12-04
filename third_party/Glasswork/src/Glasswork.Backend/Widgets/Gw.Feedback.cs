using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

/// <summary>The tone of a toast, which picks its icon and colour.</summary>
public enum ToastKind
{
    /// <summary>A neutral notice.</summary>
    Info = 0,

    /// <summary>Something succeeded.</summary>
    Success = 1,

    /// <summary>Something needs attention.</summary>
    Warning = 2,

    /// <summary>Something failed.</summary>
    Error = 3,
}

public static partial class Gw
{
    private const float ToastMaxWidthFraction = 0.6f;
    private const float ToastIconStrokeFraction = 0.12f;
    private const float ToastIconReachFraction = 0.24f;
    private const float ToastIconKneeFraction = 0.3f;
    private const float ToastIconArmFraction = 0.7f;
    private const float ToastIconDotFraction = 0.8f;
    private const float ToastIconDotRadiusFraction = 0.6f;

    private static readonly ContentToastQueue Toasts = new();

    /// <summary>
    /// Queues a toast. The host draws the queue with <see cref="DrawToasts"/> at the end of the frame; the newest
    /// toast sits at the bottom and each leaves after its seconds. Long text is cut to the queue's limit, and a full
    /// queue drops its oldest toast.
    /// </summary>
    public static void Toast(ImU8String text, ToastKind kind = ToastKind.Info, float seconds = 2.5f)
    {
        Span<char> stack = stackalloc char[ContentChars.StackLength];
        using var chars = new ContentChars(text.Span, stack);
        text.Recycle();
        Toasts.Add(chars.Span, kind, seconds);
    }

    /// <summary>
    /// Draws the queued toasts as capsules rising from the bottom centre of the main viewport, over the foreground
    /// draw list: the newest at the bottom, each sliding in and out with the Look's spring, with an icon in its kind's
    /// colour. Call it once per frame after every window, inside the frame. The capsules take the panel material's
    /// solid fill, because glass needs a current window to record into.
    /// </summary>
    public static void DrawToasts()
    {
        if (Toasts.Count == 0)
        {
            return;
        }

        var look = Frame.Look;
        var scale = Frame.Scale;
        Toasts.Advance(Frame.DeltaSeconds, look.Spring, look.ReduceMotion);
        var viewport = ImGui.GetMainViewport();
        if (Toasts.Count == 0 || viewport.IsNull)
        {
            return;
        }

        var drawList = ImGui.GetForegroundDrawList(viewport);
        var height = Px(look.ControlHeightLarge);
        var gap = Px(look.SpaceSmall);
        var margin = Px(look.SpaceExtraLarge);
        var padding = Px(look.SpaceLarge);
        var iconSize = Px(look.SpaceLarge + look.SpaceExtraSmall);
        var workWidth = viewport.WorkSize.X;
        var maxWidth = MathF.Max(height, MathF.Min(workWidth - 2f * margin, workWidth * ToastMaxWidthFraction));
        var centerX = viewport.WorkPos.X + workWidth * 0.5f;
        var baseline = viewport.WorkPos.Y + viewport.WorkSize.Y - margin;
        var radius = Corners.All(height * 0.5f);
        var shadowBlur = Px(look.SpaceMedium);
        var shadowOffset = new Vector2(0f, Px(look.SpaceExtraSmall) * 0.5f);
        for (var index = 0; index < Toasts.Count; index++)
        {
            ref readonly var toast = ref Toasts[index];
            var appear = Math.Clamp(toast.Appear.Current, 0f, 1f);
            if (appear <= 0f)
            {
                continue;
            }

            var textWidth = TextPaint.Measure(toast.Span, TextRole.Subheadline, look, scale).X;
            var width = MathF.Min(padding + iconSize + gap + textWidth + padding, maxWidth);
            var bottom = baseline - toast.Slot.Current * (height + gap) + (1f - appear) * (height + margin);
            var rect = new Rect(new Vector2(centerX - width * 0.5f, bottom - height), new Vector2(centerX + width * 0.5f, bottom));
            Paint.Shadow(drawList, rect, radius, look.CornerStyle, look.ShadowColor.MultiplyAlpha(appear), shadowBlur, shadowOffset);
            Paint.Material(drawList, rect, radius, look.CornerStyle, look.PanelMaterial, look, null, scale, appear);
            var kindColor = KindColor(look, toast.Kind).MultiplyAlpha(appear);
            var iconCenter = new Vector2(rect.X + padding + iconSize * 0.5f, rect.Center.Y);
            DrawToastIcon(drawList, iconCenter, iconSize, toast.Kind, kindColor, InkOver(kindColor).MultiplyAlpha(appear));
            var textBox = new Rect(new Vector2(iconCenter.X + iconSize * 0.5f + gap, rect.Y), new Vector2(rect.Max.X - padding, rect.Max.Y));
            TextPaint.DrawInBox(drawList, textBox, toast.Span, TextRole.Subheadline, look.Label.MultiplyAlpha(appear), look, scale);
        }
    }

    private static Color KindColor(Look look, ToastKind kind) => kind switch
    {
        ToastKind.Success => look.Success,
        ToastKind.Warning => look.Warning,
        ToastKind.Error => look.Destructive,
        _ => look.Info,
    };

    private static void DrawToastIcon(ImDrawListPtr drawList, Vector2 center, float size, ToastKind kind, Color fill, Color ink)
    {
        Paint.Circle(drawList, center, size * 0.5f, fill);
        var stroke = size * ToastIconStrokeFraction;
        var reach = size * ToastIconReachFraction;
        var dotRadius = stroke * ToastIconDotRadiusFraction;
        switch (kind)
        {
            case ToastKind.Success:
                drawList.PathLineTo(center + new Vector2(-reach, 0f));
                drawList.PathLineTo(center + new Vector2(-reach * ToastIconKneeFraction, reach * ToastIconArmFraction));
                drawList.PathLineTo(center + new Vector2(reach, -reach * ToastIconArmFraction));
                drawList.PathStroke(ink.ToAbgr(), ImDrawFlags.None, stroke);
                break;
            case ToastKind.Error:
                Paint.Hairline(drawList, center + new Vector2(-reach, -reach) * ToastIconArmFraction, center + new Vector2(reach, reach) * ToastIconArmFraction, ink, stroke);
                Paint.Hairline(drawList, center + new Vector2(reach, -reach) * ToastIconArmFraction, center + new Vector2(-reach, reach) * ToastIconArmFraction, ink, stroke);
                break;
            case ToastKind.Warning:
                Paint.Hairline(drawList, center + new Vector2(0f, -reach), center + new Vector2(0f, reach * ToastIconKneeFraction), ink, stroke);
                Paint.Circle(drawList, center + new Vector2(0f, reach * ToastIconDotFraction), dotRadius, ink);
                break;
            default:
                Paint.Circle(drawList, center + new Vector2(0f, -reach * ToastIconDotFraction), dotRadius, ink);
                Paint.Hairline(drawList, center + new Vector2(0f, -reach * ToastIconKneeFraction), center + new Vector2(0f, reach), ink, stroke);
                break;
        }
    }
}
