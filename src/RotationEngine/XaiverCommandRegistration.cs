namespace XaiverRotation.Engine;

/// <summary>Retains a successful command registration until disposal without claiming another handler.</summary>
public sealed class XaiverCommandRegistration
{
    private Delegate? ownedHandler;

    public void ObserveRegistration(bool registered, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (registered) ownedHandler = handler;
    }

    public bool ReleaseIfOwned(Delegate? currentHandler)
    {
        var owned = ownedHandler;
        ownedHandler = null; // Repeated disposal cannot remove a command registered later.
        return owned is not null && owned.Equals(currentHandler);
    }
}
