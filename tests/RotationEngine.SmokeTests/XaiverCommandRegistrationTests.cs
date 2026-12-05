using XaiverRotation.Engine;

namespace XaiverRotation.SmokeTests;

internal static class XaiverCommandRegistrationTests
{
    private static void First(string command, string args) {}
    private static void Other(string command, string args) {}

    internal static void Run()
    {
        var state = new XaiverCommandRegistration();
        Action<string, string> own = First;
        Action<string, string> other = Other;
        state.ObserveRegistration(false, own);
        if (state.ReleaseIfOwned(other) || state.ReleaseIfOwned(own))
            throw new InvalidOperationException("A failed command registration must not authorize removal.");
        state.ObserveRegistration(true, own);
        if (state.ReleaseIfOwned(other) || state.ReleaseIfOwned(own))
            throw new InvalidOperationException("Never remove a replacement or retain authority after release.");
        state.ObserveRegistration(true, own);
        if (state.ReleaseIfOwned(null))
            throw new InvalidOperationException("An already absent handler does not need removal.");
        state.ObserveRegistration(true, own);
        if (!state.ReleaseIfOwned(new Action<string, string>(First)) || state.ReleaseIfOwned(own))
            throw new InvalidOperationException("Remove the owned handler exactly once per registration.");
        Console.WriteLine("PASS: slash-command registration ownership and duplicate disposal.");
    }
}
