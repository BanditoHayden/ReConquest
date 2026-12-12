sampler uImage0 : register(s0);   
float2 uScreenResolution;
float2 uTextPosition;
float uTime;
float uLine;   
float uAnim;

float3 GoldGradient(float x)
{
    x = frac(x);
    float3 bronze = float3(0.76, 0.55, 0.25);
    float3 light  = float3(1.00, 0.85, 0.42);
    float3 yellow = float3(1.00, 0.90, 0.40);
    float3 orange = float3(0.98, 0.73, 0.28);
    float3 pale   = float3(1.00, 0.99, 0.85);

    if (x < 0.10) return lerp(bronze, light,  x / 0.10);
    if (x < 0.20) return lerp(light,  yellow, (x - 0.10) / 0.10);
    if (x < 0.55) return yellow;
    if (x < 0.63) return lerp(yellow, orange, (x - 0.55) / 0.08);
    if (x < 0.85) return lerp(orange, pale,   (x - 0.63) / 0.22);
    return lerp(pale, bronze, (x - 0.85) / 0.15);
}

float3 GetColor(float2 screenCoords)
{
    float3 gold = GoldGradient(screenCoords.x * 1.6 - uTime * 0.08);

    gold *= 1.05 - saturate(screenCoords.y) * 0.6;

    float s = screenCoords.x * 1.2 + screenCoords.y * 0.6 - uTime * 0.35;
    float band = 1.0 - abs(frac(s * 0.5) - 0.5) * 2.0;   // 0..1 triangle wave
    float shine = pow(saturate(band), 24.0);             // narrow highlight
    float3 color = lerp(gold, float3(1.0, 0.98, 0.9), shine * 0.85);

    float isSub = step(0.5, uLine);
    color = lerp(color, lerp(gold, float3(1.0, 0.95, 0.8), 0.5) * 0.9, isSub);

    return color * 1.15;
}

float4 PixelShaderFunction(float4 screenPos : VPOS, float2 coords : TEXCOORD0, float4 sampleColor : COLOR0) : COLOR0
{
    float2 screenCoords = (screenPos.xy - uTextPosition) / uScreenResolution;
    float alpha = tex2D(uImage0, coords).a;
    float3 c = GetColor(screenCoords);
    return float4(c, 1.0) * alpha * sampleColor;
}

technique Technique1
{
    pass Pass0
    {
        PixelShader = compile ps_3_0 PixelShaderFunction();
    }
}
