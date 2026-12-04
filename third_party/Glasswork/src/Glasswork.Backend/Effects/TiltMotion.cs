using System;
using System.Numerics;

namespace Glasswork.Backend;

// A tilt keeps its motion in the widget store under its id, one entry like any widget: the hover spring lifts it and
// fades the sheen, the free spring holds the pitch and the press spring the yaw.
internal static class TiltMotion
{
    public static Vector2 Angles(in WidgetMotion motion) => new(motion.Value.Current, motion.Press.Current);

    public static float Lift(in WidgetMotion motion, float lift) => 1f + (lift - 1f) * motion.Hover.Current;

    public static float Hover(in WidgetMotion motion) => motion.Hover.Current;

    public static bool IsMoving(in WidgetMotion motion) =>
        !motion.IsSettled || Away(motion.Hover.Current) || Away(motion.Value.Current) || Away(motion.Press.Current);

    public static void Wake(ref WidgetMotion motion, bool hovered, SpringSpec spec) => motion.Hover.Retarget(hovered ? 1f : 0f, spec);

    public static void Follow(ref WidgetMotion motion, Vector2 angles, bool hovered, SpringSpec spec, float deltaSeconds, bool reduceMotion)
    {
        Gw.Drive(ref motion.Value, angles.X, spec, deltaSeconds, reduceMotion);
        Gw.Drive(ref motion.Press, angles.Y, spec, deltaSeconds, reduceMotion);
        Gw.Drive(ref motion.Hover, hovered ? 1f : 0f, spec, deltaSeconds, reduceMotion);
    }

    private static bool Away(float value) => MathF.Abs(value) >= Motion.RestDistance;
}
