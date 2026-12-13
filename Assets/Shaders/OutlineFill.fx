sampler uImage0 : register(s0);

float4 FillShader(float2 coords : TEXCOORD0, float4 sampleColor : COLOR0) : COLOR0
{
    float a = tex2D(uImage0, coords).a;
    return sampleColor * a;   // premultiplied
}

technique Technique1
{
    pass FillPass
    {
        PixelShader = compile ps_2_0 FillShader();
    }
}