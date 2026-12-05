using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace Xaiver.Dalamud;

internal sealed class ActionHudWindow : Window
{
    private readonly XaiverAppearance appearance;
    public ActionHudWindow(XaiverAppearance appearance) : base("Xaiver 技能 HUD###XaiverActionHud")
    {
        this.appearance = appearance;
        Flags |= ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoCollapse;
        Size = new Vector2(275, 120);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public override void Draw()
    {
        if ((Flags & ImGuiWindowFlags.NoBackground) != 0)
            XaiverWindowSurface.DrawGlass(appearance, 0.75f);
        ControlWidgets.GcdBar();
        ControlWidgets.DrawTrace(compact: true);
        ImGui.TextDisabled("HUD 只顯示資訊，不會啟動循環。");
    }
}
