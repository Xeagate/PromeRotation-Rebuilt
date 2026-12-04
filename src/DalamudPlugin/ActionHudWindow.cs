using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Glasswork.Dalamud;

namespace Xaiver.Dalamud;

internal sealed class ActionHudWindow : Window
{
    private readonly GlassworkHost glasswork;
    public ActionHudWindow(GlassworkHost glasswork) : base("Xaiver 技能 HUD###XaiverActionHud")
    {
        this.glasswork = glasswork;
        Flags |= ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoCollapse;
        Size = new Vector2(275, 120);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public override void Draw()
    {
        if ((Flags & ImGuiWindowFlags.NoBackground) != 0)
            glasswork.DrawWindowBackground(ImGui.GetStyle().WindowRounding / glasswork.Scale, 0.75f, glasswork.Look.IsLight);
        ControlWidgets.GcdBar();
        ControlWidgets.DrawTrace(compact: true);
        ImGui.TextDisabled("HUD 只顯示資訊，不會啟動循環。");
    }
}
