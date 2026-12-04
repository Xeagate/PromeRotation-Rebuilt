namespace PromeRotation.Rebuilt.Engine;

public enum XaiverFloatingMode { Auto, Manual, Off }

/// <summary>Manual and Off both stop auto. Auto is displayed only while a real session is active.</summary>
public sealed class XaiverFloatingControlState
{
    private bool manualSelected;

    public XaiverFloatingMode VisibleMode(bool running)
    {
        if (running)
        {
            manualSelected = false;
            return XaiverFloatingMode.Auto;
        }
        return manualSelected ? XaiverFloatingMode.Manual : XaiverFloatingMode.Off;
    }

    public void Select(XaiverFloatingMode requested, bool running, Action start, Action stop)
    {
        switch (requested)
        {
            case XaiverFloatingMode.Auto:
                if (!running) start();
                break;
            case XaiverFloatingMode.Manual:
                if (running) stop();
                manualSelected = true;
                break;
            case XaiverFloatingMode.Off:
                if (running) stop();
                manualSelected = false;
                break;
        }
    }
}
