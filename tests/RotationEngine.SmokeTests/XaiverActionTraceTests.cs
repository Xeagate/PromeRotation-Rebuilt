using PromeRotation.Rebuilt.Engine;
namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverActionTraceTests
{
    internal static void Run()
    {
        var history = new XaiverActionTrace(2);
        history.Accepted(0,"invalid",0);
        history.Accepted(1,"one",1);
        history.Accepted(2,"two",2);
        history.Accepted(3,"three",3);
        if (!history.NewestFirst().Select(x => x.Row).SequenceEqual(new uint[] {3,2}))
            throw new Exception("Combat history did not retain the newest accepted actions.");
        history.Clear();
        if (history.NewestFirst().Count != 0) throw new Exception("Combat history leaked between sessions.");
    }
}
