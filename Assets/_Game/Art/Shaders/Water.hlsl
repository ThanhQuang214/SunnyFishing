// Mặt biển của SG_Water (Custom Function "Water"): màu theo chiều dọc màn hình, đáy cát + caustics nhìn xuyên
// qua nước đục, sóng nhẹ, bóng mây trôi, vệt hải lưu chạy theo hướng thoát, lấp lánh.
// Nhiễu + vân đáy đọc từ T_WaterNoise (thuộc tính _WaterNoise của SG_Water, khai báo trước phần include của graph):
// R nhiễu giá trị (64 ô / tile), GB đạo hàm (/3 + 0.5), A mạng Voronoi (16 ô / tile) — rẻ hơn nhiều so với tính hash
// trên GPU di động (Mali-G57 tụt còn 15–20 fps với bản tính bằng phép toán).
#ifndef SF_WATER_INCLUDED
#define SF_WATER_INCLUDED

// Hướng hải lưu trên mặt nước (x, z) — CurrentView đặt bằng Shader.SetGlobalVector; (0,0) = chưa có, coi như →.
float4 _SF_CurrentDir;

float SfHash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float2 SfHash2(float2 p)
{
    float n = SfHash(p);
    return float2(n, SfHash(p + n + 17.17));
}

#define SF_NOISE_CELLS 64.0
#define SF_CAUSTIC_CELLS 16.0

float4 SfNoiseTex(float2 p)
{
    return SAMPLE_TEXTURE2D(_WaterNoise, sampler_WaterNoise, p * (1.0 / SF_NOISE_CELLS));
}

float SfNoise(float2 p)
{
    return SfNoiseTex(p).r;
}

float SfFbm(float2 p)
{
    return SfNoise(p) * 0.6 + SfNoise(p * 2.03 + 7.1) * 0.3 + SfNoise(p * 4.01 + 3.7) * 0.1;
}

// Vân sáng đáy: mạng Voronoi nướng sẵn (kênh A), uốn lượn theo nhiễu trôi chậm → trông như ánh sáng loang qua sóng.
float SfCaustic(float2 p, float t)
{
    float2 wobble = SfNoiseTex(p * 1.5 + float2(t * 0.6, -t * 0.45)).gb - 0.5;
    float2 uv = (p + wobble * 0.35) * (1.0 / SF_CAUSTIC_CELLS);
    return SAMPLE_TEXTURE2D(_WaterNoise, sampler_WaterNoise, uv).a;
}

// Vị trí dọc trên màn hình (0 dưới → 1 trên) của một điểm mặt nước: màu nền bám màn hình như bản web.
float SfScreenY(float3 world)
{
    float4 clip = TransformWorldToHClip(world);
    float y = clip.y / clip.w;
    if (_ProjectionParams.x < 0) y = -y;
    return saturate(y * 0.5 + 0.5);
}

float2 SfCurrentDir()
{
    float2 d = _SF_CurrentDir.xy;
    return dot(d, d) < 1e-4 ? float2(1, 0) : normalize(d);
}

// Vệt hải lưu: nhiễu kéo dài theo hướng chảy, trôi theo hướng đó.
float SfStreaks(float2 w, float t, float speed)
{
    float2 d = SfCurrentDir();
    float2 q = float2(dot(w, d), dot(w, float2(-d.y, d.x)));
    float n = SfNoise(float2(q.x * 0.22 - t * speed * 0.22, q.y * 2.6));
    float m = SfNoise(float2(q.x * 0.07 - t * speed * 0.05, q.y * 0.35 + 11.0));
    return smoothstep(0.74, 0.92, n) * smoothstep(0.35, 0.7, m);
}

float SfSparkle(float2 w, float t)
{
    float2 cell = floor(w * 1.7);
    float2 h = SfHash2(cell);
    float2 f = frac(w * 1.7) - (0.2 + 0.6 * h);
    float tw = saturate(sin(t * (1.5 + 2.0 * h.x) + h.y * 40.0) * 4.0 - 3.0);
    return tw * smoothstep(0.07, 0.0, length(f)) * step(0.82, SfHash(cell + 3.3));
}

void Water_float(float2 UV, float4 ColorTop, float4 ColorBottom, float4 SandColor, float PlaneSize,
    float Seabed, float Caustics, float CausticScale, float Waves, float Streaks, float StreakSpeed,
    float Clouds, float Sparkle, UnityTexture2D Noise, out float3 Color)
{
    float2 w = (UV - 0.5) * PlaneSize;
    float t = _TimeParameters.x;
    float3 water = lerp(ColorBottom.rgb, ColorTop.rgb, SfScreenY(float3(w.x, 0, w.y)));

    // Vân đáy loang lổ theo mảng lớn trôi chậm, không phủ đều như đáy bể bơi.
    float patch = smoothstep(0.25, 0.75, SfNoise(w * 0.12 + float2(t * 0.02, -t * 0.015)));
    float caustic = SfCaustic(w * CausticScale, t * 0.7) * patch;
    float3 bed = SandColor.rgb * (0.85 + 0.3 * SfNoise(w * 0.8)) + caustic * Caustics;
    // Sâu / nông loang theo mảng rất lớn (trôi cực chậm): chỗ nông thấy cát rõ, chỗ sâu xanh hơn — tạo chiều sâu, không tối màu.
    float shallow = smoothstep(0.3, 0.75, SfNoise(w * 0.045 + float2(13.0, t * 0.004)));
    water = lerp(water, bed, saturate(Seabed * lerp(0.45, 1.6, shallow))) + caustic * Caustics * (0.08 + 0.14 * shallow);
    water *= lerp(0.95, 1.02, shallow);

    float wave = SfFbm(w * 0.45 + float2(t * 0.12, t * 0.07)) - SfFbm(w * 0.45 - float2(t * 0.09, -t * 0.05) + 5.0);
    water *= 1.0 + wave * Waves;

    float cloud = smoothstep(0.5, 0.8, SfFbm(w * 0.035 + float2(t * 0.012, t * 0.006)));
    water *= 1.0 - cloud * Clouds;

    water += SfStreaks(w, t, StreakSpeed) * Streaks + SfSparkle(w, t) * Sparkle;
    Color = water;
}

void Water_half(float2 UV, float4 ColorTop, float4 ColorBottom, float4 SandColor, float PlaneSize,
    float Seabed, float Caustics, float CausticScale, float Waves, float Streaks, float StreakSpeed,
    float Clouds, float Sparkle, UnityTexture2D Noise, out float3 Color)
{
    Water_float(UV, ColorTop, ColorBottom, SandColor, PlaneSize, Seabed, Caustics, CausticScale, Waves,
        Streaks, StreakSpeed, Clouds, Sparkle, Noise, Color);
}

#endif
