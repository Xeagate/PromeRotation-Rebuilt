namespace XaiverRotation.Engine;

public static partial class XaiverCasterRotation
{
    public static XaiverCasterPlan EvaluatePictomancer(XaiverCasterState state,
        int palette, int whitePaint, bool blackPaint, bool monochrome, bool freeSubtractivePalette)
    {
        ValidateGauge(palette, 100);
        ValidateGauge(whitePaint, 5);
        if (!CanEvaluate(state)) return default;
        var gcd = blackPaint && monochrome ? FirstReady(state, XaiverCasterIntent.CometInBlack)
            : whitePaint == 5 && !monochrome ? FirstReady(state, XaiverCasterIntent.HolyInWhite) : default;
        var offGcd = state.BurstWindow ? FirstReady(state, XaiverCasterIntent.StarryMuse) : default;
        if (offGcd == XaiverCasterIntent.None && !monochrome && (palette >= 50 || freeSubtractivePalette))
            offGcd = FirstReady(state, XaiverCasterIntent.SubtractivePalette);
        return Finish(state, gcd, offGcd);
    }
}
