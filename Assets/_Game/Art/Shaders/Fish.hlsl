// Thân cá của SG_Fish (Custom Function "FishBody"): bụng sáng nhẹ, lưng đậm nhẹ cùng tông, vảy cung so le hai bên sườn,
// sườn tối dần từ mép trên xuống mặt nước để mặt trên tách khỏi thân (thấy khối).
// Chỉ áp lên thân (mặt nạ Col: R vây, G lòng trắng mắt, B con ngươi = 0 ở thân). Không texture.
#ifndef SF_FISH_INCLUDED
#define SF_FISH_INCLUDED

// Vảy: lưới hàng so le trên mặt bên (z = dọc thân, y = cao), mỗi ô một cung tròn mảnh mở về phía đuôi.
float SfScaleArcs(float3 posOS, float size)
{
    float2 p = float2(posOS.z, posOS.y) / max(size, 1e-3);
    p.x += floor(p.y) * 0.5;
    float2 f = frac(p) - float2(0.5, 0.0);
    float r = length(f);
    // Cung mềm (bán kính 0.5 ô, dày ~0.16), nửa trên ô; mép mờ để ở cỡ nhỏ không thành chấm li ti.
    return smoothstep(0.34, 0.46, r) * (1.0 - smoothstep(0.46, 0.6, r)) * smoothstep(0.55, 0.1, f.y);
}

void FishBody_float(float3 Color, float4 Mask, float3 PosOS, float3 NormalOS, float BellyLighten, float BackDarken,
    float ScaleStrength, float ScaleSize, float SideDarken, out float3 Out)
{
    float body = 1.0 - saturate(Mask.r + Mask.g + Mask.b);
    float up = normalize(NormalOS).y;
    float3 c = Color;
    c = lerp(c, c + (1.0 - c) * BellyLighten, saturate(-up) * body);
    c = lerp(c, c * (1.0 - BackDarken), saturate(up) * body);
    float side = pow(saturate(1.0 - abs(up)), 3.0);
    c *= 1.0 - SfScaleArcs(PosOS, ScaleSize) * ScaleStrength * body * side;
    // Thân cao từ y -0.25 (mặt nước) tới 0.25 (mép trên) — Fish_v2.blend.
    float low = saturate((0.25 - PosOS.y) * 2.0);
    c *= 1.0 - SideDarken * (1.0 - saturate(up)) * (0.3 + 0.7 * low) * body;
    Out = c;
}

void FishBody_half(float3 Color, float4 Mask, float3 PosOS, float3 NormalOS, float BellyLighten, float BackDarken,
    float ScaleStrength, float ScaleSize, float SideDarken, out float3 Out)
{
    FishBody_float(Color, Mask, PosOS, NormalOS, BellyLighten, BackDarken, ScaleStrength, ScaleSize, SideDarken, Out);
}

#endif
