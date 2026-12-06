// Shared helpers for the relic machine UI shaders (Survivors/UI/HellMachine, MagmaPool, HellAura, ReelWindow).
// Everything works on "art pixels" (screen px / pixel size) so the procedural parts match the pixel-art sprites:
// value noise + fbm, 4x4 Bayer dither, pixel lava (6 dithered tones), heartbeat pulse, rising pixel embers.
// Globals set by RelicChestScreen: _RelicMachineHeat (0 idle .. 1 full spin), _RelicMachineFlash (landing burst),
// _RelicReelSpeed (0..1 reel speed). Time = _SurvivorsUiTime (unscaled; the screen runs at timeScale 0).
#ifndef SURVIVORS_HELL_LAVA_INCLUDED
#define SURVIVORS_HELL_LAVA_INCLUDED

float _SurvivorsUiTime;
float _RelicMachineHeat;
float _RelicMachineFlash;
float _RelicReelSpeed;

float hl_hash(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float hl_noise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = hl_hash(i);
    float b = hl_hash(i + float2(1, 0));
    float c = hl_hash(i + float2(0, 1));
    float d = hl_hash(i + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

float hl_fbm(float2 p)
{
    float v = 0.0;
    float a = 0.5;
    for (int k = 0; k < 4; k++)
    {
        v += a * hl_noise(p);
        p = p * 2.03 + 17.1;
        a *= 0.5;
    }
    return v / 0.9375;
}

static const float hl_bayerTable[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

// 0..1 threshold for art pixel px.
float hl_bayer(float2 px)
{
    uint x = (uint)abs(px.x) & 3u;
    uint y = (uint)abs(px.y) & 3u;
    return (hl_bayerTable[x + y * 4u] + 0.5) / 16.0;
}

// Two thumps per beat, 0..1.
float hl_heartbeat(float t)
{
    float ph = frac(t * 0.85);
    float a = (ph - 0.03) * 16.0;
    float b = (ph - 0.2) * 16.0;
    return saturate(exp(-a * a) + 0.65 * exp(-b * b));
}

// Lava heat 0..1 at art pixel p (y up): black crust plates, glowing fault lines, hotter pools, slow churn.
float hl_lava(float2 p, float t)
{
    float2 q = p * 0.045;
    float2 w = float2(hl_fbm(q * 1.7 + float2(t * 0.11, -t * 0.05)),
                      hl_fbm(q * 1.7 + float2(3.7 - t * 0.07, 8.1 + t * 0.09)));
    float n = hl_fbm(q + (w - 0.5) * 2.2 + float2(t * 0.03, t * 0.06));
    float crack = pow(saturate(1.0 - abs(n * 2.0 - 1.0)), 4.0);
    float pool = smoothstep(0.5, 0.85, hl_noise(q * 1.1 + float2(-t * 0.06, t * 0.02)));
    float pulse = 0.85 + 0.15 * sin(t * 2.3 + n * 9.0);
    float h = saturate((crack * 0.85 + pool * 0.3 + (w.x - 0.45) * 0.3) * pulse);
    return pow(h, 1.3); // mostly dark crust, bright only on the faults
}

static const float3 hl_tones[6] =
{
    float3(0.055, 0.012, 0.012),
    float3(0.21, 0.02, 0.015),
    float3(0.55, 0.05, 0.02),
    float3(0.92, 0.2, 0.03),
    float3(1.0, 0.55, 0.1),
    float3(1.0, 0.88, 0.52),
};

// One of 6 lava tones, Bayer-dithered like the baked pixel art. boost lifts the heat (spin, surface crust).
float3 hl_lavaColor(float2 px, float t, float boost)
{
    float h = saturate(hl_lava(px, t) + boost);
    int level = (int)clamp(floor(h * 5.0 + hl_bayer(px)), 0.0, 5.0);
    return hl_tones[level];
}

// Rising 1 px embers (with a dimmer pixel under each) on the art pixel grid, y up. rate scales the rise speed.
float hl_embers(float2 px, float t, float rate)
{
    const float colW = 9.0;
    const float cellH = 22.0;
    float cx = floor(px.x / colW);
    float hc = hl_hash(float2(cx, 7.1));
    float y = px.y - t * lerp(14.0, 34.0, hc) * rate - hc * 300.0;
    float cy = floor(y / cellH);
    float h = hl_hash(float2(cx, cy));
    if (h < 0.55)
        return 0.0;
    float ex = cx * colW + 1.0 + floor(hl_hash(float2(cy, cx + 3.3)) * (colW - 2.0)) + round(sin(t * 1.7 + h * 20.0) * 1.2);
    float ey = floor(frac(h * 13.7) * (cellH - 3.0)) + 1.0;
    float ly = floor(y - cy * cellH);
    if (px.x != ex)
        return 0.0;
    float v = ly == ey ? 1.0 : (ly == ey - 1.0 ? 0.45 : 0.0);
    return v * lerp(0.5, 1.0, frac(h * 7.7));
}

#endif
