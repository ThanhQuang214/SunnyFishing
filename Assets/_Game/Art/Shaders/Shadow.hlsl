// Bóng nhận cho shader Unlit (Custom Function "ReceiveShadow" trong SG_Prop, SG_Fish; WaterSurface.hlsl gọi SfMainShadow cho nước):
// đọc shadowmap đèn chính trực tiếp (không cần keyword shadow trong graph), rồi pha màu bóng nhạt thay vì nhân đen — giữ nguyên
// màu đã chốt ngoài bóng.
// shortcut: luôn dùng cascade 0 → mọi URP asset có bóng phải để 1 cascade; cần nhiều cascade thì chuyển sang keyword _MAIN_LIGHT_SHADOWS_CASCADE.
#ifndef SF_SHADOW_INCLUDED
#define SF_SHADOW_INCLUDED

#ifndef SHADERGRAPH_PREVIEW
// 1 = sáng hoàn toàn, 0 = trong bóng (đã tính độ mạnh bóng của đèn và mờ dần ở rìa khoảng cách bóng).
// soft = false: 1 lần đọc cứng (rẻ) dù URP bật bóng mềm.
float SfMainShadow(float3 posWS, bool soft = true)
{
    float4 coord = float4(mul(_MainLightWorldToShadow[0], float4(posWS, 1.0)).xyz, 0.0);
    ShadowSamplingData data = GetMainLightShadowSamplingData();
    half4 shadowParams = GetMainLightShadowParams();
    float atten = soft && shadowParams.y > 0.0
        ? SampleShadowmapFiltered(TEXTURE2D_SHADOW_ARGS(_MainLightShadowmapTexture, sampler_LinearClampCompare), coord, data)
        : SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, coord.xyz);
    atten = LerpWhiteTo(atten, shadowParams.x);
    atten = BEYOND_SHADOW_FAR(coord) ? 1.0 : atten;
    return lerp(atten, 1.0, GetMainLightShadowFade(posWS));
}

float3 SfShadowTint(float3 color, float atten, float4 shadowColor, float strength)
{
    return color * lerp(float3(1.0, 1.0, 1.0), shadowColor.rgb, (1.0 - atten) * strength);
}
#endif

void ReceiveShadow_float(float3 Color, float3 PosWS, float3 NormalWS, float4 ShadowColor, float Strength, out float3 Out)
{
#ifdef SHADERGRAPH_PREVIEW
    Out = Color;
#else
    float atten = SfMainShadow(PosWS);
    // Mặt quay lưng với đèn đã có tối giả (_LightDir) → bỏ bóng ở đó, cũng tránh sọc (acne) ở mép sáng–tối.
    atten = lerp(1.0, atten, saturate(dot(normalize(NormalWS), _MainLightPosition.xyz) * 4.0));
    Out = SfShadowTint(Color, atten, ShadowColor, Strength);
#endif
}

void ReceiveShadow_half(float3 Color, float3 PosWS, float3 NormalWS, float4 ShadowColor, float Strength, out float3 Out)
{
    ReceiveShadow_float(Color, PosWS, NormalWS, ShadowColor, Strength, Out);
}

#endif
