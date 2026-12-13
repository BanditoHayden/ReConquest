sampler uImage0 : register(s0);
float2 texelSize;
float thickness;

float4 Pick(float4 best, float2 uv)
{
    float4 s = tex2D(uImage0, uv);
    return lerp(best, s, step(best.a, s.a));
}

float4 DilateShader(float2 coords : TEXCOORD0) : COLOR0
{
    float4 center = tex2D(uImage0, coords);
    float2 o = texelSize * thickness;
    float2 d = o * 0.7071;

    float4 best = float4(0, 0, 0, 0);
    best = Pick(best, coords + float2(o.x, 0));
    best = Pick(best, coords + float2(-o.x, 0));
    best = Pick(best, coords + float2(0, o.y));
    best = Pick(best, coords + float2(0, -o.y));
    best = Pick(best, coords + float2(d.x, d.y));
    best = Pick(best, coords + float2(-d.x, d.y));
    best = Pick(best, coords + float2(d.x, -d.y));
    best = Pick(best, coords + float2(-d.x, -d.y));

    return best * (1.0 - center.a);
}

technique Technique1
{
    pass DilatePass
    {
        PixelShader = compile ps_2_0 DilateShader();
    }
}