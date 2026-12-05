using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Interface.Windowing;

namespace Xaiver.Dalamud;

internal sealed class ActionHudWindow : Window
{
    private readonly XaiverAppearance appearance;
    private readonly Configuration configuration;
    public ActionHudWindow(XaiverAppearance appearance, Configuration configuration) : base("Xaiver 技能 HUD###XaiverActionHud")
    {
        this.appearance = appearance;
        this.configuration = configuration;
        Flags |= ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoCollapse;
        Size = new Vector2(275, 120);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public override bool DrawConditions() =>
        !configuration.HudCombatOnly ||
        (Plugin.ClientState.IsLoggedIn && Plugin.Condition[ConditionFlag.InCombat]);

    public override void Draw()
    {
        if ((Flags & ImGuiWindowFlags.NoBackground) != 0)
            XaiverWindowSurface.DrawGlass(appearance, 0.75f);
        ControlWidgets.GcdBar();
        ControlWidgets.DrawTrace(compact: true);
        ImGui.TextDisabled("HUD 只顯示資訊，不會啟動循環。");
    }
}
