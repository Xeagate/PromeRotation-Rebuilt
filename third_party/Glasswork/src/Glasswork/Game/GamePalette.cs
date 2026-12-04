using System;
using System.Threading;
using Glasswork.Charts;

namespace Glasswork.Game;

/// <summary>
/// The role, job and rarity colours of one Look, worked out together the first time a Look asks and kept while the
/// tokens they derive from stay the same, so reading a colour every frame costs a comparison of nine tokens.
/// </summary>
internal sealed class GamePalette
{
    /// <summary>The contrast role and job colours keep against the background and the cards: the bar for large text and graphics.</summary>
    public const float JobContrast = 3f;

    /// <summary>The contrast rarity colours keep against the background and the cards: the bar for body text.</summary>
    public const float RarityContrast = 4.5f;

    /// <summary>How many classes and jobs the palette knows: the rows the game ships today, 0 to 43.</summary>
    public const int RowCount = 44;

    private const int CacheSlots = 4;
    private const int RoleCount = 8;
    private const int RarityCount = 8;
    private const int SearchSteps = 24;
    private const float LightnessFloor = 0.02f;
    private const float LightnessCeiling = 0.98f;

    // sqrt(1.05 * 0.05) - 0.05: the relative luminance black and white contrast with equally; darker backgrounds take lighter colours.
    private const float EvenContrastLuminance = 0.17913f;

    // A job's lightness ladder: four steps of ten CIE L* units, kept a little above the 3:1 line and short of white on a dark background.
    private const int LadderSteps = 4;
    private const float LadderStep = 10f;
    private const float LadderFloorContrast = 3.15f;
    private const float DarkLadderCeiling = 88f;
    private const float LightLadderFloor = 22f;

    private static readonly GamePalette?[] Cache = new GamePalette?[CacheSlots];
    private static int nextSlot;

    private readonly Tokens tokens;
    private readonly Color[] roles = new Color[RoleCount];
    private readonly Color[] jobs = new Color[RowCount];
    private readonly Color[] rarities = new Color[RarityCount];

    private GamePalette(in Tokens tokens)
    {
        this.tokens = tokens;
        var background = tokens.Background with { A = 1f };
        var card = Composite(tokens.SecondaryBackground, background);
        for (var role = 0; role < RoleCount; role++)
        {
            roles[role] = BuildRole(in tokens, (JobRole)role, background, card);
        }

        for (var row = 0; row < RowCount; row++)
        {
            jobs[row] = BuildJob(in tokens, (uint)row, background, card);
        }

        for (var rarity = 0; rarity < RarityCount; rarity++)
        {
            rarities[rarity] = BuildRarity(in tokens, (ItemRarity)rarity, background, card);
        }
    }

    /// <summary>The palette of <paramref name="look"/>, built once for its current tokens and reused while they hold.</summary>
    public static GamePalette For(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        var tokens = new Tokens(look);
        for (var slot = 0; slot < CacheSlots; slot++)
        {
            var cached = Volatile.Read(ref Cache[slot]);
            if (cached != null && cached.tokens == tokens)
            {
                return cached;
            }
        }

        var built = new GamePalette(in tokens);
        var target = (Interlocked.Increment(ref nextSlot) & int.MaxValue) % CacheSlots;
        Volatile.Write(ref Cache[target], built);
        return built;
    }

    /// <summary>The colour of <paramref name="role"/>; an undefined role takes the colour of <see cref="JobRole.None"/>.</summary>
    public Color Role(JobRole role) => (uint)role < RoleCount ? roles[(int)role] : roles[(int)JobRole.None];

    /// <summary>The colour of the class or job in row <paramref name="row"/>; a row the game does not ship takes the colour of <see cref="JobRole.None"/>.</summary>
    public Color Job(uint row) => row < RowCount ? jobs[row] : roles[(int)JobRole.None];

    /// <summary>The colour of <paramref name="rarity"/>; an undefined rarity takes the common colour.</summary>
    public Color Rarity(ItemRarity rarity) => (uint)rarity < RarityCount ? rarities[(int)rarity] : rarities[(int)ItemRarity.Common];

    /// <summary>
    /// <paramref name="color"/> made opaque and moved lighter on a dark backdrop or darker on a light one until it holds
    /// <paramref name="target"/> against <paramref name="background"/> and then against <paramref name="card"/>, keeping
    /// its hue and saturation; it stops at the lightness band's end when even that falls short.
    /// </summary>
    public static Color Hold(Color color, Color background, Color card, float target) =>
        HoldAgainst(HoldAgainst(color with { A = 1f }, background, target), card, target);

    /// <summary>The CIE lightness L*, 0 to 100, of a relative luminance.</summary>
    public static float LightnessOf(float luminance)
    {
        const float Epsilon = 216f / 24389f;
        const float Kappa = 24389f / 27f;
        return luminance > Epsilon ? 116f * MathF.Cbrt(luminance) - 16f : Kappa * luminance;
    }

    /// <summary>The relative luminance of a CIE lightness L*.</summary>
    public static float LuminanceOf(float lightness)
    {
        const float Kappa = 24389f / 27f;
        const float KneeLightness = 8f;
        if (lightness <= KneeLightness)
        {
            return lightness / Kappa;
        }

        var root = (lightness + 16f) / 116f;
        return root * root * root;
    }

    /// <summary>The colour of hue and saturation whose relative luminance is <paramref name="luminance"/>, found on the HSL lightness axis.</summary>
    public static Color WithLuminance(float hue, float saturation, float luminance)
    {
        var low = 0f;
        var high = 1f;
        for (var step = 0; step < SearchSteps; step++)
        {
            var middle = (low + high) * 0.5f;
            if (ChartPalette.FromHsl(hue, saturation, middle, 1f).RelativeLuminance < luminance)
            {
                low = middle;
                continue;
            }

            high = middle;
        }

        return ChartPalette.FromHsl(hue, saturation, (low + high) * 0.5f, 1f);
    }

    private static Color BuildRole(in Tokens tokens, JobRole role, Color background, Color card)
    {
        if (role == JobRole.None)
        {
            var grey = Composite(tokens.SecondaryLabel, background);
            return Hold(grey, background, card, JobContrast);
        }

        var family = JobTable.Family(role, tokens.ColorVision);
        var (_, saturation, lightness) = ChartPalette.ToHsl(tokens.Source(family.Token));
        return Hold(ChartPalette.FromHsl(Wrap(family.Hue), saturation, lightness, 1f), background, card, JobContrast);
    }

    private Color BuildJob(in Tokens tokens, uint row, Color background, Color card)
    {
        var colourRow = JobTable.ColourRow(row);
        var role = JobTable.Role(colourRow);
        if (role == JobRole.None)
        {
            return roles[(int)JobRole.None];
        }

        var family = JobTable.Family(role, tokens.ColorVision);
        var slot = JobTable.Slot(colourRow);
        var (_, saturation, _) = ChartPalette.ToHsl(tokens.Source(family.Token));
        var anchor = LightnessOf(roles[(int)role].RelativeLuminance);
        var lightness = LadderLightness(anchor, slot.Level, background, card);
        var color = WithLuminance(Wrap(family.Hue + slot.HueOffset), saturation, LuminanceOf(lightness));
        return Hold(color, background, card, JobContrast);
    }

    private static Color BuildRarity(in Tokens tokens, ItemRarity rarity, Color background, Color card)
    {
        var color = rarity switch
        {
            ItemRarity.Uncommon => Color.FromHex(0xA6E37E),
            ItemRarity.Rare => Color.FromHex(0x7FA6FF),
            ItemRarity.Relic => Color.FromHex(0xB98CFF),
            ItemRarity.Aetherial => Color.FromHex(0xFF8FC4),
            _ => tokens.Label,
        };
        return Hold(color, background, card, RarityContrast);
    }

    // The four levels sit one ladder step apart, the second at the role colour's own lightness; the ladder slides as a
    // whole to stay between the 3:1 line and the band's far end, so the steps stay apart even when the role colour sits
    // near either end. Higher levels stand further from the background: lighter on a dark one, darker on a light one.
    private static float LadderLightness(float anchor, int level, Color background, Color card)
    {
        var span = LadderStep * (LadderSteps - 1);
        if (IsDark(background))
        {
            var floor = LightnessOf(MathF.Max(DarkLimit(background), DarkLimit(card)));
            var first = anchor - LadderStep;
            first -= MathF.Max(0f, first + span - DarkLadderCeiling);
            first = MathF.Max(first, floor);
            return first + LadderStep * level;
        }

        var ceiling = LightnessOf(MathF.Min(LightLimit(background), LightLimit(card)));
        var lightest = anchor + LadderStep;
        lightest += MathF.Max(0f, LightLadderFloor - (lightest - span));
        lightest = MathF.Min(lightest, ceiling);
        return lightest - LadderStep * level;
    }

    private static float DarkLimit(Color background) => LadderFloorContrast * (background.RelativeLuminance + 0.05f) - 0.05f;

    private static float LightLimit(Color background) => (background.RelativeLuminance + 0.05f) / LadderFloorContrast - 0.05f;

    private static bool IsDark(Color background) => background.RelativeLuminance < EvenContrastLuminance;

    private static Color HoldAgainst(Color color, Color background, float target)
    {
        if (Color.ContrastRatio(color, background) >= target)
        {
            return color;
        }

        var (hue, saturation, lightness) = ChartPalette.ToHsl(color);
        var limit = IsDark(background) ? LightnessCeiling : LightnessFloor;
        var extreme = ChartPalette.FromHsl(hue, saturation, limit, 1f);
        if (Color.ContrastRatio(extreme, background) < target)
        {
            return extreme;
        }

        var failing = lightness;
        var passing = limit;
        for (var step = 0; step < SearchSteps; step++)
        {
            var middle = (failing + passing) * 0.5f;
            if (Color.ContrastRatio(ChartPalette.FromHsl(hue, saturation, middle, 1f), background) >= target)
            {
                passing = middle;
                continue;
            }

            failing = middle;
        }

        return ChartPalette.FromHsl(hue, saturation, passing, 1f);
    }

    private static Color Composite(Color over, Color under) =>
        new(over.R * over.A + under.R * (1f - over.A), over.G * over.A + under.G * (1f - over.A), over.B * over.A + under.B * (1f - over.A));

    private static float Wrap(float hue)
    {
        var wrapped = hue % 360f;
        return wrapped < 0f ? wrapped + 360f : wrapped;
    }

    private readonly record struct Tokens(
        Color Background, Color SecondaryBackground, Color Label, Color SecondaryLabel, Color Link, Color Success, Color Destructive, Color Warning, ColorVision ColorVision)
    {
        public Tokens(Look look)
            : this(look.Background, look.SecondaryBackground, look.Label, look.SecondaryLabel, look.Link, look.Success, look.Destructive, look.Warning, look.ColorVision)
        {
        }

        public Color Source(JobTable.Token token) => token switch
        {
            JobTable.Token.Success => Success,
            JobTable.Token.Destructive => Destructive,
            JobTable.Token.Warning => Warning,
            _ => Link,
        };
    }
}
