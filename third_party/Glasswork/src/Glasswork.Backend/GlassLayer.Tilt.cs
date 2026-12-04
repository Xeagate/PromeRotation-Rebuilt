using System;

namespace Glasswork.Backend;

public sealed unsafe partial class GlassLayer
{
    private const int InitialTiltCaptures = 8;

    private nint[] tiltCaptures = new nint[InitialTiltCaptures];
    private int tiltCaptureCount;
    private bool tiltCapturing;

    internal bool IsCapturingTilt => tiltCapturing;

    internal int TiltCaptureCount => tiltCaptureCount;

    // Glass drawn inside a tilt takes its own capture outside any group or shared run: the tilt moves its shapes after
    // recording, while a group's or a shared run's capture region is fixed when each member is recorded.
    internal void BeginTiltCapture()
    {
        tiltCapturing = true;
        tiltCaptureCount = 0;
    }

    internal void EndTiltCapture()
    {
        tiltCapturing = false;
        tiltCaptureCount = 0;
    }

    internal void WarpTiltCaptures(int start, int end, in TiltWarp warp)
    {
        if (warp.IsIdentity)
        {
            return;
        }

        var last = Math.Min(end, tiltCaptureCount);
        for (var index = Math.Max(0, start); index < last; index++)
        {
            var request = (GlassRequest*)tiltCaptures[index];
            if (request->Frame != frame)
            {
                continue;
            }

            for (var shapeIndex = 0; shapeIndex < request->ShapeCount; shapeIndex++)
            {
                request->Shapes[shapeIndex] = warp.Apply(in request->Shapes[shapeIndex]);
            }
        }
    }

    private bool TakeForTilt(GlassRequest* request)
    {
        if (!tiltCapturing)
        {
            return false;
        }

        if (tiltCaptureCount == tiltCaptures.Length)
        {
            Array.Resize(ref tiltCaptures, tiltCaptures.Length * 2);
        }

        tiltCaptures[tiltCaptureCount++] = (nint)request;
        sharedRun = null;
        return true;
    }
}
