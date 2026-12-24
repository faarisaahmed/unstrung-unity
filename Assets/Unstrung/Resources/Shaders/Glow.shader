// Unlit light and marks. _Shape: 0 soft disc, 1 light shaft, 2 ring, 3 tailor's-chalk telegraph,
// 4 slash crescent, 5 fluffy tuft, 6 thread bit, 7 vertical backdrop gradient, 8 plain
Shader "Unstrung/Glow"
{
    Properties
    {
        [HDR]_Color("Color", Color) = (1,1,1,1)
        _Color2("Color 2", Color) = (0,0,0,1)
        _Shape("Shape", Float) = 0
        _Fill("Fill / progress", Range(0,1)) = 0
        _Size("World size", Vector) = (1,1,0,0)
        [Enum(UnityEngine.Rendering.BlendMode)]_Src("Src", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)]_Dst("Dst", Float) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)]_ZTest("ZTest", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend [_Src] [_Dst] ZWrite Off Cull Off ZTest [_ZTest]
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _Color2, _Size; float _Shape, _Fill, _Src, _Dst, _ZTest;
            CBUFFER_END
            struct A { float4 p:POSITION; float2 uv:TEXCOORD0; float4 c:COLOR; };
            struct Vy { float4 p:SV_POSITION; float2 uv:TEXCOORD0; float4 c:COLOR; };
            Vy V(A i) { Vy o; o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; o.c = i.c; return o; }
            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5); }
            float vn(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(hash(i), hash(i+float2(1,0)), f.x), lerp(hash(i+float2(0,1)), hash(i+1), f.x), f.y); }
            float4 F(Vy i) : SV_Target
            {
                float4 col = _Color * i.c; float2 q = i.uv * 2 - 1; float r = length(q), a = 1;
                if (_Shape < 0.5) { a = saturate(1 - r); a = a * a * (3 - 2 * a); }
                else if (_Shape < 1.5)
                {
                    float e = saturate(1 - abs(q.x)); a = e * e * smoothstep(0, 0.12, i.uv.y) * smoothstep(1, 0.75, i.uv.y) ;
                    a *= 0.55 + 0.45 * vn(float2(i.uv.x * 7 + _Time.y * 0.12, i.uv.y * 0.8 - _Time.y * 0.05));
                }
                else if (_Shape < 2.5) { a = smoothstep(_Size.x, 0, abs(r - 0.82)); }
                else if (_Shape < 3.5)
                {
                    // tailor's chalk: a rough outline drawn on the cloth, hatched in as the blow comes
                    float2 px = i.uv * _Size.xy; float wob = (vn(px * 1.7 + _Size.yx) - .5) * .13; float rad = min(.32, .4 * min(_Size.x, _Size.y)); float2 d = abs(px - _Size.xy * .5) - (_Size.xy * .5 - .1 - rad);
                    float sd = length(max(d, 0)) + min(max(d.x, d.y), 0) - rad + wob, grain = smoothstep(.3, .62, vn(px * 11 + 3) * .55 + vn(px * 27) * .45), inside = smoothstep(-.02, -.09, sd);
                    float rim = smoothstep(.075, .025, abs(sd + .06)) * (.35 + .65 * grain), up = smoothstep(.05, -.05, i.uv.y - _Fill * 1.06);
                    float hatch = smoothstep(.2, .09, abs(frac((px.x + px.y) * 1.9 + wob * 3) - .5)) * (.25 + .75 * grain);
                    a = saturate(rim * (.55 + .4 * _Fill) + inside * (.05 + up * (.1 + .42 * hatch)));
                }
                else if (_Shape < 4.5)
                {
                    float r2 = length(q - float2(-0.34 - 0.25 * _Fill, 0));
                    a = smoothstep(1.0, 0.93, r) * smoothstep(0.90, 1.05, r2 + 0.05) * smoothstep(-0.75, 0.2, q.x);
                    a *= 0.75 + 0.35 * step(0.5, frac(r * 9)); a *= saturate(1.6 - _Fill * 1.6);
                }
                else if (_Shape < 5.5) { float n = vn(q * 3.1 + 7) * 0.45 + vn(q * 8) * 0.25; a = smoothstep(0.95, 0.45, r + n * 0.6); col.rgb *= 0.75 + 0.4 * (q.y * 0.5 + 0.5); }
                else if (_Shape < 6.5) { a = smoothstep(0.30, 0.18, abs(q.y - 0.45 * sin(q.x * 3))) * smoothstep(1, 0.85, abs(q.x)); }
                else if (_Shape < 7.5) { col.rgb = lerp(_Color2.rgb, _Color.rgb, smoothstep(0, 1, i.uv.y + 0.25 * (vn(i.uv * 4) - 0.5))); return float4(col.rgb, 1); }
                col.a *= a; return col;
            }
            ENDHLSL
        }
    }
}
