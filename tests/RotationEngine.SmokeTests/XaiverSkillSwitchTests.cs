using System.Text.Json;
using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverSkillSwitchTests
{
    public static void Run()
    {
        var config = new Dictionary<uint, HashSet<uint>>();
        if (!XaiverSkillSwitches.Allows(null, 31, 100) || !XaiverSkillSwitches.Allows(config, 31, 100))
            throw new Exception("Existing installs must allow skills by default.");
        if (!XaiverSkillSwitches.Set(config, 31, 101, false) ||
            XaiverSkillSwitches.Set(config, 31, 101, false) ||
            XaiverSkillSwitches.Allows(config, 31, 101) ||
            XaiverSkillSwitches.Allows(config, 31, 100, 101) ||
            !XaiverSkillSwitches.Allows(config, 31, 100, 102) ||
            !XaiverSkillSwitches.Allows(config, 38, 100, 101))
            throw new Exception("Exact action, adjusted row or job isolation failed.");
        XaiverSkillSwitches.Set(config, 31, 100, false);
        var saved = JsonSerializer.Deserialize<Dictionary<uint, HashSet<uint>>>(JsonSerializer.Serialize(config))!;
        if (XaiverSkillSwitches.Allows(saved, 31, 100, 102) || XaiverSkillSwitches.Allows(saved, 31, 101) ||
            !XaiverSkillSwitches.Set(saved, 31, 100, true) || !XaiverSkillSwitches.Set(saved, 31, 101, true) ||
            saved.Count != 0 || !XaiverSkillSwitches.Allows(saved, 31, 100, 101) ||
            XaiverSkillSwitches.Allows(saved, 0, 101) || XaiverSkillSwitches.Allows(saved, 31, 0))
            throw new Exception("Skill exercise did not survive round-trip, reset or invalid-action validation.");
    }
}
