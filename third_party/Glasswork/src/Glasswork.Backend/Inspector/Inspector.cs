using System.Runtime.CompilerServices;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

/// <summary>
/// Makes any Glasswork screen explain itself. While <see cref="Enabled"/>, every <see cref="Gw"/> item and every
/// surface node records what it is (its kind, its id or key, its rect, the colours it painted with) into a buffer the
/// inspector owns and clears every frame; while it is off nothing is recorded and nothing is drawn, and the only work
/// left is the hotkey check. One per host: <c>GlassworkHost.Inspector</c> is created with the host, opens with
/// Ctrl+Shift+<see cref="Hotkey"/>, and is driven by the host's frame. A host of its own calls
/// <see cref="BeginFrame"/> after opening the <see cref="Frame"/> and <see cref="EndFrame"/> after its last widget.
/// </summary>
public sealed class Inspector
{
    private static Inspector? recordingInspector;

    private readonly InspectorBuffer buffer = new();
    private readonly InspectorOverlay overlay;
    private bool enabled;

    /// <summary>An inspector that is off, with Ctrl+Shift+I as its hotkey.</summary>
    public Inspector()
    {
        overlay = new InspectorOverlay(RuntimeHelpers.GetHashCode(this));
    }

    /// <summary>True between <see cref="BeginFrame"/> and <see cref="EndFrame"/> of an enabled inspector: the hooks in the widgets, the paint helpers and the surface host record only then, and check this first.</summary>
    internal static bool Recording { get; private set; }

    /// <summary>The buffer the hooks write into while <see cref="Recording"/>, or null.</summary>
    internal static InspectorBuffer? Target => recordingInspector?.buffer;

    /// <summary>Shows the inspector from the next <see cref="BeginFrame"/> on, or hides it; turning it off drops the pinned element and gives the record buffer's memory back.</summary>
    public bool Enabled
    {
        get => enabled;
        set
        {
            if (enabled == value)
            {
                return;
            }

            enabled = value;
            if (!value)
            {
                Stop();
            }
        }
    }

    /// <summary>The key that toggles the inspector together with Ctrl and Shift, checked in <see cref="BeginFrame"/>; I by default, <see cref="ImGuiKey.None"/> for no hotkey.</summary>
    public ImGuiKey Hotkey { get; set; } = ImGuiKey.I;

    /// <summary>The frame's records, for the overlay and the tests.</summary>
    internal InspectorBuffer Buffer => buffer;

    /// <summary>The overlay's state, for the tests.</summary>
    internal InspectorOverlay Overlay => overlay;

    /// <summary>Turns the inspector on when it is off and off when it is on.</summary>
    public void Toggle() => Enabled = !enabled;

    /// <summary>
    /// Call once per frame inside an ImGui frame, after <see cref="Frame.Begin"/> and before the first widget: toggles
    /// the inspector when Ctrl+Shift+<see cref="Hotkey"/> was pressed, and when it is enabled clears the buffer and
    /// starts recording.
    /// </summary>
    public void BeginFrame()
    {
        if (HotkeyPressed())
        {
            Toggle();
        }

        if (!enabled)
        {
            return;
        }

        buffer.Clear();
        recordingInspector = this;
        Recording = true;
    }

    /// <summary>
    /// Call once per frame after the last widget and its window have ended, before <see cref="Frame.End"/>: stops
    /// recording and, when the inspector is enabled, draws it over everything on the foreground draw list. While it is
    /// on, a transparent window over the main viewport takes the pointer: hovering outlines the element under it, a
    /// click pins its card, Escape unpins, and the panel's cross turns the inspector off.
    /// </summary>
    public void EndFrame()
    {
        if (recordingInspector == this)
        {
            Recording = false;
        }

        if (!enabled || !Frame.IsOpen)
        {
            return;
        }

        if (!overlay.Draw(buffer, Hotkey))
        {
            Enabled = false;
        }
    }

    /// <summary>Stops recording for a stretch the inspector should not see (a surface painting the nodes it records itself); returns whether it was recording, for <see cref="ResumeRecording"/>.</summary>
    internal static bool PauseRecording()
    {
        var was = Recording;
        Recording = false;
        return was;
    }

    /// <summary>Resumes what <see cref="PauseRecording"/> stopped.</summary>
    internal static void ResumeRecording(bool was) => Recording = was;

    private bool HotkeyPressed()
    {
        if (Hotkey == ImGuiKey.None || !ImGui.IsKeyPressed(Hotkey, false))
        {
            return false;
        }

        var inputOutput = ImGui.GetIO();
        return inputOutput.KeyCtrl && inputOutput.KeyShift;
    }

    private void Stop()
    {
        if (recordingInspector == this)
        {
            Recording = false;
            recordingInspector = null;
        }

        overlay.Unpin();
        buffer.Release();
    }
}
