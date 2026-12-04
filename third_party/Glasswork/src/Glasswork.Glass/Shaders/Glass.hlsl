#define MaxShapes 4

SamplerState LinearClamp : register(s0);
SamplerState LinearWrap : register(s1);
Texture2D Backdrop : register(t0);
Texture2D BlurredBackdrop : register(t1);
Texture2D CoarseBackdrop : register(t2);
Texture2D RimeTexture : register(t3);
Texture2D RimeWipe : register(t4);

cbuffer BlurConstants : register(b0)
{
    float4 BlurSource;
    float4 BlurMapping;
};

cbuffer GlassConstants : register(b1)
{
    float4 ShapeBounds[MaxShapes];
    float4 ShapeCurve[MaxShapes];
    float4 UnionBounds;
    float4 SharpSize;
    float4 BlurredSize;
    float4 CoarseSize;
    float4 Capture;
    float4 Scene;
    float4 Rim;
    float4 Frosting;
    float4 TintColor;
    float4 Film;
    float4 Light;
    float4 Shadow;
    float4 Glow;
    float4 Motion;
    float4 Noise;
    float4 Ice;
};

static const float3 LumaWeights = float3(0.2126, 0.7152, 0.0722);
static const float SchlickBase = 0.04;
static const float DitherStep = 1.0 / 255.0;
static const float GrainUnit = 1.0 / 16777216.0;
static const float3 MilkyWhite = float3(0.97, 0.975, 1.0);
static const float3 IceTint = float3(0.86, 0.93, 1.0);
static const float RimeWhitening = 0.4;
static const float DisplayGamma = 2.2;
// White ink reaches the WCAG 4.5:1 ratio over a relative luminance of 1.05 / 4.5 - 0.05 = 0.183; 0.17 keeps a margin
// for the dither and the eight-bit target.
static const float LegibleLuminance = 0.17;
// The brightest channel bounds the relative luminance from above (the weights sum to one), so a colour whose channels
// all sit at or under this, just under LegibleLuminance^(1 / DisplayGamma) = 0.44690, cannot pass LegibleLuminance:
// its dim is exactly zero without the four powers.
static const float DarkEnoughChannel = 0.4468;

float4 FullscreenVS(uint vertexId : SV_VertexID) : SV_Position
{
    float2 corner = float2((vertexId << 1) & 2, vertexId & 2);
    return float4(corner.x * 2.0 - 1.0, 1.0 - corner.y * 2.0, 0.0, 1.0);
}

float4 SampleBlurInput(float2 texel)
{
    float2 clamped = clamp(texel, 0.5, BlurSource.xy - 0.5);
    return Backdrop.SampleLevel(LinearClamp, clamped * BlurSource.zw, 0.0);
}

float4 DownsamplePS(float4 position : SV_Position) : SV_Target
{
    float2 source = position.xy * BlurMapping.x;
    float offset = BlurMapping.y;
    float4 sum = SampleBlurInput(source) * 4.0;
    sum += SampleBlurInput(source + float2(-offset, -offset));
    sum += SampleBlurInput(source + float2(offset, -offset));
    sum += SampleBlurInput(source + float2(-offset, offset));
    sum += SampleBlurInput(source + float2(offset, offset));
    return sum * (1.0 / 8.0);
}

float4 UpsamplePS(float4 position : SV_Position) : SV_Target
{
    float2 source = position.xy * BlurMapping.x;
    float offset = BlurMapping.y;
    float4 sum = SampleBlurInput(source + float2(-offset * 2.0, 0.0));
    sum += SampleBlurInput(source + float2(offset * 2.0, 0.0));
    sum += SampleBlurInput(source + float2(0.0, -offset * 2.0));
    sum += SampleBlurInput(source + float2(0.0, offset * 2.0));
    sum += SampleBlurInput(source + float2(-offset, -offset)) * 2.0;
    sum += SampleBlurInput(source + float2(offset, -offset)) * 2.0;
    sum += SampleBlurInput(source + float2(-offset, offset)) * 2.0;
    sum += SampleBlurInput(source + float2(offset, offset)) * 2.0;
    return sum * (1.0 / 12.0);
}

float Luma(float3 colour)
{
    return dot(colour, LumaWeights);
}

float3 SampleSharp(float2 pixel)
{
    float2 texel = clamp(pixel - Capture.xy, 0.5, SharpSize.xy - 0.5);
    return Backdrop.SampleLevel(LinearClamp, texel * SharpSize.zw, 0.0).rgb;
}

float3 SampleBlurred(float2 pixel)
{
    float2 texel = clamp((pixel - Capture.xy) * Capture.z, 0.5, BlurredSize.xy - 0.5);
    return BlurredBackdrop.SampleLevel(LinearClamp, texel * BlurredSize.zw, 0.0).rgb;
}

float3 SampleCoarse(float2 pixel)
{
    float2 texel = clamp((pixel - Capture.xy) * Capture.w, 0.5, CoarseSize.xy - 0.5);
    return CoarseBackdrop.SampleLevel(LinearClamp, texel * CoarseSize.zw, 0.0).rgb;
}

float3 SampleBackdrop(float2 pixel, float frost)
{
    float3 result;
    if (frost >= 0.999)
    {
        result = SampleBlurred(pixel);
    }
    else if (frost <= 0.001)
    {
        result = SampleSharp(pixel);
    }
    else
    {
        result = lerp(SampleSharp(pixel), SampleBlurred(pixel), frost);
    }

    return result;
}

float AverageLuminance()
{
    float2 center = (UnionBounds.xy + UnionBounds.zw) * 0.5;
    float2 quarter = (UnionBounds.zw - UnionBounds.xy) * 0.25;
    float3 sum = SampleCoarse(center);
    sum += SampleCoarse(center + quarter);
    sum += SampleCoarse(center - quarter);
    sum += SampleCoarse(center + float2(quarter.x, -quarter.y));
    sum += SampleCoarse(center + float2(-quarter.x, quarter.y));
    return Luma(sum * 0.2);
}

float3 Tone(float3 colour, float averageLuma)
{
    float luma = Luma(colour);
    colour = lerp(luma.xxx, colour, Frosting.w);
    if (Film.x >= 0.0)
    {
        float3 liftWhite = Scene.z > 0.5 ? MilkyWhite : float3(1.0, 1.0, 1.0);
        colour = lerp(colour, liftWhite, Film.x);
    }
    else
    {
        colour *= 1.0 + Film.x * averageLuma;
    }

    if (TintColor.a > 0.0)
    {
        float3 tint = TintColor.rgb * lerp(0.3, 1.0, luma);
        colour = lerp(colour, tint, TintColor.a);
    }

    return colour;
}

float RelativeLuminance(float3 colour)
{
    return dot(pow(saturate(colour), DisplayGamma), LumaWeights);
}

float LegibilityDim(float3 surround)
{
    float dim = 0.0;
    [branch]
    if (max(max(surround.r, surround.g), surround.b) > DarkEnoughChannel)
    {
        float luminance = RelativeLuminance(surround);
        dim = luminance <= LegibleLuminance ? 0.0 : 1.0 - pow(LegibleLuminance / luminance, 1.0 / DisplayGamma);
    }

    return dim;
}

float SuperellipseLength(float2 corner, float exponent)
{
    float result;
    if (exponent <= 2.001)
    {
        result = length(corner);
    }
    else
    {
        result = pow(pow(corner.x, exponent) + pow(corner.y, exponent), 1.0 / exponent);
    }

    return result;
}

float ShapeDistance(float2 pixel, float4 bounds, float radius, float exponent, float thickness)
{
    float2 local = abs(pixel - bounds.xy) - (bounds.zw - radius);
    float2 corner = max(local, 0.0);
    float filled = min(max(local.x, local.y), 0.0) + SuperellipseLength(corner, exponent) - radius;
    float result;
    if (thickness > 0.0)
    {
        result = max(filled, -(filled + thickness));
    }
    else
    {
        result = filled;
    }

    return result;
}

float SmoothMin(float first, float second, float smoothness)
{
    float result;
    if (smoothness <= 0.0)
    {
        result = min(first, second);
    }
    else
    {
        float blend = saturate(0.5 + 0.5 * (second - first) / smoothness);
        result = lerp(second, first, blend) - smoothness * blend * (1.0 - blend);
    }

    return result;
}

float SceneDistance(float2 pixel, bool standIn)
{
    int shapeCount = (int)Scene.x;
    float radius = standIn ? ShapeCurve[0].z : ShapeCurve[0].x;
    float fieldDistance = ShapeDistance(pixel, ShapeBounds[0], radius, ShapeCurve[0].y, ShapeCurve[0].w);
    for (int index = 1; index < shapeCount; index++)
    {
        float otherRadius = standIn ? ShapeCurve[index].z : ShapeCurve[index].x;
        float other = ShapeDistance(pixel, ShapeBounds[index], otherRadius, ShapeCurve[index].y, ShapeCurve[index].w);
        fieldDistance = SmoothMin(fieldDistance, other, Scene.y);
    }

    return fieldDistance;
}

float2 SceneNormal(float2 pixel)
{
    const float epsilon = 1.0;
    float horizontal = SceneDistance(pixel + float2(epsilon, 0.0), true) - SceneDistance(pixel - float2(epsilon, 0.0), true);
    float vertical = SceneDistance(pixel + float2(0.0, epsilon), true) - SceneDistance(pixel - float2(0.0, epsilon), true);
    float2 gradient = float2(horizontal, vertical);
    float lengthSquared = dot(gradient, gradient);
    return lengthSquared < 1e-8 ? float2(0.0, -1.0) : gradient * rsqrt(lengthSquared);
}

float RimSlope(float depthIntoRim)
{
    float remaining = 1.0 - depthIntoRim;
    float remainingSquared = remaining * remaining;
    float circular = remaining * rsqrt(max(1.0 - remainingSquared, 1e-4));
    float squircle = remaining * remainingSquared * pow(max(1.0 - remainingSquared * remainingSquared, 1e-4), -0.75);
    return lerp(squircle, circular, Rim.z);
}

float RefractionOffset(float slope)
{
    float inverseHypotenuse = rsqrt(1.0 + slope * slope);
    float sinIncidence = slope * inverseHypotenuse;
    float cosIncidence = inverseHypotenuse;
    float sinTransmission = sinIncidence / max(Rim.w, 1.0001);
    float cosTransmission = sqrt(saturate(1.0 - sinTransmission * sinTransmission));
    float numerator = sinIncidence * cosTransmission - cosIncidence * sinTransmission;
    float denominator = cosIncidence * cosTransmission + sinIncidence * sinTransmission;
    return numerator / max(denominator, 1e-4) * Rim.y;
}

float2 LensedPoint(float2 pixel, float inside)
{
    float2 center = (UnionBounds.xy + UnionBounds.zw) * 0.5;
    float2 halfSize = (UnionBounds.zw - UnionBounds.xy) * 0.5;
    float normalised = saturate(inside / max(min(halfSize.x, halfSize.y), 1.0));
    // LiquidGlass lens profile 1 - b (c e)^(-d x - a) with a 0.7, b 2.3, c 5.2, d 6.9.
    float profile = 1.0 - 2.3 * pow(5.2 * 2.718281828, -6.9 * normalised - 0.7);
    float magnification = pow(max(profile, 0.001), 3.0 * Motion.w);
    return center + (pixel - center) * magnification;
}

float2 FlowWarp(float2 pixel)
{
    float time = Motion.z;
    float2 phase = pixel * 0.012;
    float2 warp = float2(
        sin(phase.y + time * 0.52) + 0.6 * sin(phase.y * 2.2 - time * 0.41),
        cos(phase.x + time * 0.47) + 0.6 * cos(phase.x * 2.3 + time * 0.33));
    return warp * Motion.y;
}

float Dither(float2 pixel)
{
    float3 seed = frac(pixel.xyx * float3(0.1031, 0.11369, 0.13787));
    seed += dot(seed, seed.yzx + 19.19);
    return frac((seed.x + seed.y) * seed.z) - 0.5;
}

// MurmurHash3's fmix32 finaliser (public domain).
uint GrainHash(uint value)
{
    value ^= value >> 16;
    value *= 0x85EBCA6Bu;
    value ^= value >> 13;
    value *= 0xC2B2AE35u;
    value ^= value >> 16;
    return value;
}

// Two uniform draws from the pixel's whole-number position, summed into a triangular value from -1 to 1 centred on 0,
// so the grain adds no brightness on average and, tied to the screen, never flickers.
float Grain(float2 pixel)
{
    uint2 cell = (uint2)pixel;
    uint first = GrainHash(cell.x * 0x9E3779B1u ^ GrainHash(cell.y + 0x632BE5ABu));
    uint second = GrainHash(first ^ 0x5BD1E995u);
    return (float)(first >> 8) * GrainUnit + (float)(second >> 8) * GrainUnit - 1.0;
}

// The rime under a pixel and how far it bends the backdrop. The texture's alpha is the ice, its texels Noise.zw of a
// pixel and its tiles anchored on the shapes' union, so the crystals move with the glass; Noise.y scales it. A wipe mask
// (Ice.y), stretched over the union, keeps the ice where its alpha is 1 and clears it where it is 0. The bend follows
// the ice's slope, two taps a pixel apart, Ice.x pixels at a full step.
float SampleRime(float2 pixel, out float2 bend)
{
    float2 local = pixel - UnionBounds.xy;
    float2 uv = local * Noise.zw;
    float ice = RimeTexture.SampleLevel(LinearWrap, uv, 0.0).a;
    float wipe = 1.0;
    [branch]
    if (Ice.y > 0.0)
    {
        wipe = RimeWipe.SampleLevel(LinearClamp, local / max(UnionBounds.zw - UnionBounds.xy, 1.0), 0.0).a;
    }

    bend = float2(0.0, 0.0);
    [branch]
    if (Ice.x > 0.0)
    {
        float across = RimeTexture.SampleLevel(LinearWrap, uv + float2(Noise.z, 0.0), 0.0).a;
        float down = RimeTexture.SampleLevel(LinearWrap, uv + float2(0.0, Noise.w), 0.0).a;
        bend = float2(across - ice, down - ice) * (Ice.x * Noise.y * wipe);
    }

    return ice * Noise.y * wipe;
}

// Ice frosts the glass where it lies and whitens it a little toward a cool tint.
float3 Rimed(float3 colour, float rime)
{
    return lerp(colour, IceTint, rime * RimeWhitening);
}

float DimmingLuminance()
{
    float averageLuma = 0.0;
    [branch]
    if (Film.x < 0.0)
    {
        averageLuma = AverageLuminance();
    }

    return averageLuma;
}

// The frosted read toned and dimmed for legibility with one read of each copy: the blurred read serves both the frost
// and the legibility estimate, which GlassPS takes at the same point.
float3 FrostedColour(float2 samplePoint, float frost, float averageLuma)
{
    float3 blurred = float3(0.0, 0.0, 0.0);
    [branch]
    if (frost > 0.001 || Film.y > 0.0)
    {
        blurred = SampleBlurred(samplePoint);
    }

    float3 frosted = blurred;
    [branch]
    if (frost < 0.999)
    {
        float3 sharp = SampleSharp(samplePoint);
        frosted = frost <= 0.001 ? sharp : lerp(sharp, blurred, frost);
    }

    float3 colour = Tone(frosted, averageLuma);
    [branch]
    if (Film.y > 0.0)
    {
        float3 surround = colour;
        [branch]
        if (frost < 0.999)
        {
            surround = Tone(blurred, averageLuma);
        }

        colour = saturate(colour) * (1.0 - Film.y * LegibilityDim(surround));
    }

    return colour;
}

float3 AddGlow(float3 colour, float2 pixel)
{
    [branch]
    if (Glow.z > 0.0)
    {
        float glowDistance = length(pixel - Glow.xy);
        float glow = saturate(1.0 - glowDistance / max(Glow.w, 1.0));
        colour += Glow.z * glow * glow;
    }

    return colour;
}

float4 Finish(float3 colour, float2 pixel, float coverage, float shadow)
{
    colour += Dither(pixel) * DitherStep;
    [branch]
    if (Noise.x > 0.0)
    {
        colour += Grain(pixel) * Noise.x;
    }

    float alpha = coverage * Scene.w;
    return float4(saturate(colour) * alpha, alpha + shadow * (1.0 - alpha));
}

float4 GlassPS(float4 position : SV_Position) : SV_Target
{
    float2 pixel = position.xy;
    float fieldDistance = SceneDistance(pixel, false);
    float coverage = saturate(0.5 - fieldDistance);

    float shadow = 0.0;
    if (Shadow.x > 0.0 && coverage < 1.0)
    {
        float shadowDistance = SceneDistance(pixel - Shadow.zw, false);
        float falloff = 1.0 - smoothstep(-Shadow.y * 0.25, Shadow.y, shadowDistance);
        shadow = Shadow.x * falloff * falloff * (1.0 - coverage);
    }

    if (coverage <= 0.0)
    {
        if (shadow <= 0.0005)
        {
            discard;
        }

        return float4(0.0, 0.0, 0.0, shadow);
    }

    float inside = -fieldDistance;
    float depthIntoRim = saturate(inside / max(Rim.x, 1.0));
    bool inRim = depthIntoRim < 1.0;

    float2 samplePoint = pixel;
    [branch]
    if (Motion.w > 0.0)
    {
        samplePoint = LensedPoint(pixel, inside);
    }

    [branch]
    if (Motion.y > 0.0)
    {
        samplePoint += FlowWarp(pixel);
    }

    float frost = Frosting.y;
    float2 normal = float2(0.0, -1.0);
    float slope = 0.0;
    float offset = 0.0;
    if (inRim)
    {
        normal = SceneNormal(pixel);
        slope = RimSlope(depthIntoRim);
        offset = RefractionOffset(slope);
        frost *= Frosting.z > 0.0 ? smoothstep(0.0, Frosting.z, depthIntoRim) : 1.0;
    }

    float rime = 0.0;
    [branch]
    if (Noise.y > 0.0)
    {
        float2 bend;
        rime = SampleRime(pixel, bend);
        frost = lerp(frost, 1.0, rime);
        samplePoint += bend;
    }

    float3 colour;
    float dispersion = Frosting.x;
    if (inRim && dispersion > 0.0 && offset > 0.01)
    {
        colour.r = SampleBackdrop(samplePoint - normal * (offset * (1.0 - dispersion)), frost).r;
        colour.g = SampleBackdrop(samplePoint - normal * offset, frost).g;
        colour.b = SampleBackdrop(samplePoint - normal * (offset * (1.0 + dispersion)), frost).b;
    }
    else
    {
        colour = SampleBackdrop(samplePoint - normal * offset, frost);
    }

    float averageLuma = DimmingLuminance();
    colour = Tone(colour, averageLuma);
    [branch]
    if (Film.y > 0.0)
    {
        float3 surround = Tone(SampleBlurred(samplePoint), averageLuma);
        colour = saturate(colour) * (1.0 - Film.y * LegibilityDim(surround));
    }

    if (inRim)
    {
        float3 normal3 = normalize(float3(normal * slope, 1.0));
        float fresnel = SchlickBase + (1.0 - SchlickBase) * pow(1.0 - normal3.z, 5.0);
        float facing = dot(normal, Light.xy);
        float frontLobe = pow(saturate(facing), 2.0);
        float backLobe = 0.4 * pow(saturate(-facing), 3.0);
        float proximity = 1.0 - depthIntoRim;
        float glowBand = proximity * proximity * proximity;
        float rimBand = 1.0 - smoothstep(0.0, max(Film.w, 0.5), inside - 0.5);
        float lobes = frontLobe + backLobe;
        colour += Film.z * lobes * (0.7 * fresnel + 0.2 * glowBand + 0.45 * rimBand);

        float edgeLine = 1.0 - smoothstep(0.0, max(Motion.x, 0.5), inside - 0.5);
        colour += Light.w * edgeLine * lerp(0.35, 1.0, saturate(facing * 0.5 + 0.5));
        colour *= 1.0 - Light.z * proximity * saturate(-facing);
    }

    [branch]
    if (Noise.y > 0.0)
    {
        colour = Rimed(colour, rime);
    }

    return Finish(AddGlow(colour, pixel), pixel, coverage, shadow);
}

// GlassPS for a material with no refraction, no lobes, no inner shadow, no glow, no lens and no flow warp, which the
// renderer picks for such constants (the BlurOnly and Reduced rungs): the same pixels for far less arithmetic. The rim
// normal is only taken where the hairline shows, the average luminance only under a dimming film, and the legibility
// estimate reuses the frosted read when that read is the blurred copy already.
float4 GlassFrostPS(float4 position : SV_Position) : SV_Target
{
    float2 pixel = position.xy;
    float fieldDistance = SceneDistance(pixel, false);
    float coverage = saturate(0.5 - fieldDistance);

    float shadow = 0.0;
    if (Shadow.x > 0.0 && coverage < 1.0)
    {
        float shadowDistance = SceneDistance(pixel - Shadow.zw, false);
        float falloff = 1.0 - smoothstep(-Shadow.y * 0.25, Shadow.y, shadowDistance);
        shadow = Shadow.x * falloff * falloff * (1.0 - coverage);
    }

    if (coverage <= 0.0)
    {
        if (shadow <= 0.0005)
        {
            discard;
        }

        return float4(0.0, 0.0, 0.0, shadow);
    }

    float inside = -fieldDistance;
    float depthIntoRim = saturate(inside / max(Rim.x, 1.0));
    bool inRim = depthIntoRim < 1.0;
    float frost = Frosting.y;
    if (inRim)
    {
        frost *= Frosting.z > 0.0 ? smoothstep(0.0, Frosting.z, depthIntoRim) : 1.0;
    }

    float rime = 0.0;
    float2 samplePoint = pixel;
    [branch]
    if (Noise.y > 0.0)
    {
        float2 bend;
        rime = SampleRime(pixel, bend);
        frost = lerp(frost, 1.0, rime);
        samplePoint += bend;
    }

    float3 colour = FrostedColour(samplePoint, frost, DimmingLuminance());
    float edgeLine = 1.0 - smoothstep(0.0, max(Motion.x, 0.5), inside - 0.5);
    [branch]
    if (inRim && edgeLine > 0.0)
    {
        float facing = dot(SceneNormal(pixel), Light.xy);
        colour += Light.w * edgeLine * lerp(0.35, 1.0, saturate(facing * 0.5 + 0.5));
    }

    [branch]
    if (Noise.y > 0.0)
    {
        colour = Rimed(colour, rime);
    }

    return Finish(colour, pixel, coverage, shadow);
}

// GlassPS for the pixels GlassRenderer.TryInteriorRect places deeper than the bezel inside one filled shape, clear of
// its corners: there the coverage is 1, no shadow falls, every rim term is skipped and the refraction offset is 0, which
// leaves the frosted read where the lens and the flow warp move it, the tone, the legibility dim, the glow, the dither
// and the grain.
float4 GlassInteriorPS(float4 position : SV_Position) : SV_Target
{
    float2 pixel = position.xy;
    float2 samplePoint = pixel;
    [branch]
    if (Motion.w > 0.0)
    {
        samplePoint = LensedPoint(pixel, -SceneDistance(pixel, false));
    }

    [branch]
    if (Motion.y > 0.0)
    {
        samplePoint += FlowWarp(pixel);
    }

    float frost = Frosting.y;
    float rime = 0.0;
    [branch]
    if (Noise.y > 0.0)
    {
        float2 bend;
        rime = SampleRime(pixel, bend);
        frost = lerp(frost, 1.0, rime);
        samplePoint += bend;
    }

    float3 colour = FrostedColour(samplePoint, frost, DimmingLuminance());
    [branch]
    if (Noise.y > 0.0)
    {
        colour = Rimed(colour, rime);
    }

    return Finish(AddGlow(colour, pixel), pixel, 1.0, 0.0);
}
