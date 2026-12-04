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
        var fresh = XaiverSkillPressFrame.Sample(1000, 1000);
        var released = XaiverSkillPressFrame.Sample(1120, 1000);
        if (fresh.Press != 1 || fresh.Flash != 1 || released.Press != 0 || released.Flash is <= 0 or >= 1 ||
            XaiverSkillPressFrame.Sample(1340, 1000) != default || XaiverSkillPressFrame.Sample(1000, 1001) != default ||
            XaiverSkillPressFrame.Sample(1000, 0) != default)
            throw new Exception("The icon must press and release, then fade, without repeating on old or missing actions.");
        history.Clear();
        if (history.NewestFirst().Count != 0) throw new Exception("Combat history leaked between sessions.");
    }
}
