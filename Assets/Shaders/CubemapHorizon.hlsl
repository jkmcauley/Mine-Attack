#ifndef CUBEMAP_HORIZON_INCLUDED
#define CUBEMAP_HORIZON_INCLUDED

TEXTURECUBE(_Tex);
SAMPLER(sampler_Tex);

CBUFFER_START(UnityPerMaterial)
    float _YawSpan;
    float _LatMin;
    float _LatMax;
CBUFFER_END

struct Attributes
{
    float4 positionOS : POSITION;
    float2 uv : TEXCOORD0;
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv : TEXCOORD0;
};

Varyings vert(Attributes input)
{
    Varyings output;
    output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
    output.uv = input.uv;
    return output;
}

half4 frag(Varyings input) : SV_Target
{
    float lon = (input.uv.x - 0.5) * _YawSpan;
    float lat = lerp(_LatMin, _LatMax, input.uv.y);
    float cl = cos(lat);
    float3 dir = float3(sin(lon) * cl, sin(lat), cos(lon) * cl);
    return SAMPLE_TEXTURECUBE(_Tex, sampler_Tex, dir);
}

#endif
