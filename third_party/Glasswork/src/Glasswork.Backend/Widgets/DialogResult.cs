namespace Glasswork.Backend;

/// <summary>What <see cref="Gw.Alert"/> reports: nothing while it is open or closed, the button that closed it on the frame it closes.</summary>
public enum DialogResult
{
    /// <summary>The alert is open, or was not.</summary>
    None = 0,

    /// <summary>The confirm button closed the alert this frame.</summary>
    Confirmed,

    /// <summary>The cancel button closed the alert this frame.</summary>
    Cancelled,
}
