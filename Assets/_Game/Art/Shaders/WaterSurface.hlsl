// Mặt nước của SG_Water (Custom Function "WaterSurface", sau "Water"): thêm độ sâu và cảm giác vật nổi trên mặt nước.
//  - Bóng đáy: bóng thứ hai ở đáy cát, lệch theo tia nhìn xuyên qua lớp nước sâu _BedDepth → thấy nước có chiều sâu.
//  - Bóng mặt nước như các vật khác (Shadow.hlsl).
//  - Viền bọt + hơi tối quanh vật nổi (cá, thùng, băng, đá): mặt nạ ô _ContactMask do WaterContactView đặt (MaterialPropertyBlock).
//  - Khối sóng + lấp lánh nắng: pháp tuyến sóng lớn từ nhiễu so với đèn chính; lấp lánh tắt trong bóng.
#ifndef SF_WATER_SURFACE_INCLUDED
#define SF_WATER_SURFACE_INCLUDED

#include "Assets/_Game/Art/Shaders/Water.hlsl"
#include "Assets/_Game/Art/Shaders/Shadow.hlsl"

TEXTURE2D(_ContactMask);
SAMPLER(sampler_ContactMask);
// xy = góc mặt nạ (thế giới x, z), zw = 1 / kích thước (m); z = 0 → chưa có mặt nạ.
float4 _ContactRect;

#ifndef SHADERGRAPH_PREVIEW
// SfNoise kèm đạo hàm (kênh GB của T_WaterNoise, lưu d/3 + 0.5): x = giá trị, yz = d/dp.
float3 SfNoiseD(float2 p)
{
    float3 n = SfNoiseTex(p).rgb;
    return float3(n.r, (n.gb - 0.5) * 3.0);
}

float2 SfFbmSlope(float2 p)
{
    return SfNoiseD(p).yz * 0.6 + SfNoiseD(p * 2.03 + 7.1).yz * (0.3 * 2.03) + SfNoiseD(p * 4.01 + 3.7).yz * (0.1 * 4.01);
}

// Độ dốc sóng lớn của Water_float (UV của mặt nước = toạ độ thế giới x, z): 6 lần nhiễu thay vì 18 (sai phân hữu hạn).
float2 SfWaveSlope(float2 w, float t)
{
    return 0.45 * (SfFbmSlope(w * 0.45 + float2(t * 0.12, t * 0.07)) - SfFbmSlope(w * 0.45 - float2(t * 0.09, -t * 0.05) + 5.0));
}

// Khối sóng: sườn quay về nắng sáng lên, sườn khuất hơi tối (−1..1); kèm vài đốm lấp lánh nhỏ chỉ trên sườn được nắng.
float SfWaveLight(float2 w, float t, out float sparkle)
{
    float2 slope = SfWaveSlope(w, t);
    float3 n = normalize(float3(-slope.x * 1.5, 1.0, -slope.y * 1.5));
    float facing = dot(n, _MainLightPosition.xyz) - _MainLightPosition.y;
    sparkle = smoothstep(0.9, 0.97, SfNoise(w * 5.0 + float2(t * 0.9, -t * 0.7))) * smoothstep(0.04, 0.12, facing);
    return clamp(facing * 4.0, -1.0, 1.0);
}

// 0 = nước trống, 1 = giữa vật nổi; làm mờ 5 điểm để viền tròn.
float SfContact(float2 w)
{
    if (_ContactRect.z <= 0.0) return 0.0;
    float2 uv = (w - _ContactRect.xy) * _ContactRect.zw;
    float2 d = 0.2 * _ContactRect.zw;
    float m = SAMPLE_TEXTURE2D(_ContactMask, sampler_ContactMask, uv).r * 0.4;
    m += SAMPLE_TEXTURE2D(_ContactMask, sampler_ContactMask, uv + float2(d.x, 0)).r * 0.15;
    m += SAMPLE_TEXTURE2D(_ContactMask, sampler_ContactMask, uv - float2(d.x, 0)).r * 0.15;
    m += SAMPLE_TEXTURE2D(_ContactMask, sampler_ContactMask, uv + float2(0, d.y)).r * 0.15;
    m += SAMPLE_TEXTURE2D(_ContactMask, sampler_ContactMask, uv - float2(0, d.y)).r * 0.15;
    return m;
}

float3 SfFoam(float3 c, float2 w, float t, float foam)
{
    float m = SfContact(w);
    float edge = m + (SfNoise(w * 2.5 + float2(t * 0.8, -t * 0.6)) - 0.5) * 0.18;
    // Dải bọt sát mép ô (m ≈ 0.5 là mép ô; thân cá hẹp hơn ô nên dải lộ ra ngay sát thân).
    float ring = smoothstep(0.18, 0.32, edge) * (1.0 - smoothstep(0.5, 0.68, edge));
    c *= 1.0 - smoothstep(0.0, 0.5, m) * 0.1 * foam;
    return lerp(c, float3(1.0, 1.0, 1.0), ring * foam);
}
#endif

void WaterSurface_float(float3 Color, float3 PosWS, float3 NormalWS, float4 ShadowColor, float Strength,
    float BedDepth, float BedShadow, float Foam, float Glint, out float3 Out)
{
#ifdef SHADERGRAPH_PREVIEW
    Out = Color;
#else
    float t = _TimeParameters.x;
    float3 view = GetWorldSpaceNormalizeViewDir(PosWS);
    // Điểm đáy cát nhìn thấy qua điểm này: đi tiếp theo tia nhìn xuống sâu BedDepth.
    float3 bed = PosWS - view * (BedDepth / max(view.y, 0.2));
    // Bóng đáy mờ sẵn (BedShadow thấp) → đọc cứng 1 lần là đủ.
    float3 c = SfShadowTint(Color, SfMainShadow(bed, false), ShadowColor, BedShadow);
    c = SfFoam(c, PosWS.xz, t, Foam);
    float sparkle;
    float relief = SfWaveLight(PosWS.xz, t, sparkle);
    c *= 1.0 + relief * Glint * 0.12;
    float atten = SfMainShadow(PosWS);
    c = SfShadowTint(c, atten, ShadowColor, Strength);
    Out = c + sparkle * Glint * 0.6 * atten;
#endif
}

void WaterSurface_half(float3 Color, float3 PosWS, float3 NormalWS, float4 ShadowColor, float Strength,
    float BedDepth, float BedShadow, float Foam, float Glint, out float3 Out)
{
    WaterSurface_float(Color, PosWS, NormalWS, ShadowColor, Strength, BedDepth, BedShadow, Foam, Glint, Out);
}

#endif
