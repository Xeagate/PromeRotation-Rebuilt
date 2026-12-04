using Glasswork.Glass;

namespace Glasswork.Backend;

internal struct QualityLadder
{
    public const double BudgetMilliseconds = 0.5;
    public const int StepDownFrames = 20;
    public const int RecoverFrames = 180;
    private const double RecoverFraction = 0.5;

    private GlassQuality lastCeiling;
    private bool started;
    private int overBudgetFrames;
    private int underBudgetFrames;

    public double Budget;

    public GlassQuality Quality { get; private set; }

    public readonly double EffectiveBudget => Budget > 0 ? Budget : BudgetMilliseconds;

    public void Advance(GlassQuality ceiling, double milliseconds, int draws)
    {
        var budget = EffectiveBudget;
        if (!started || ceiling != lastCeiling)
        {
            started = true;
            lastCeiling = ceiling;
            Quality = ceiling;
            overBudgetFrames = 0;
            underBudgetFrames = 0;
        }

        if (draws == 0)
        {
            overBudgetFrames = 0;
            underBudgetFrames = 0;
            return;
        }

        if (milliseconds > budget)
        {
            underBudgetFrames = 0;
            overBudgetFrames++;
            if (overBudgetFrames >= StepDownFrames && Quality < GlassQuality.Reduced)
            {
                Quality++;
                overBudgetFrames = 0;
            }

            return;
        }

        overBudgetFrames = 0;
        if (milliseconds >= budget * RecoverFraction || Quality <= ceiling)
        {
            underBudgetFrames = 0;
            return;
        }

        underBudgetFrames++;
        if (underBudgetFrames < RecoverFrames)
        {
            return;
        }

        Quality--;
        underBudgetFrames = 0;
    }
}
