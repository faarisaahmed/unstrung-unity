// The one surface shader: cloth, felt, yarn, wood, lacquer and steel are all settings of it, so every
// object in the frame shares the same light response, fuzz rim and fog.
Shader "Unstrung/Fabric"
{
    Properties
    {
        _Color("Color", Color) = (1,1,1,1)
        _Ink("Ink (deep) color", Color) = (0.04,0.05,0.09,1)
        _Top("Top color", Color) = (1,1,1,1)
        _TopAmount("Top amount", Range(0,1)) = 0
        _Detail("Detail (N.xy, height, albedo)", 2D) = "gray" {}
        _Scale("Detail scale", Float) = 1
        _Bump("Bump", Range(0,2)) = 1
        _UvMode("0 object, 1 mesh uv, 2 world", Float) = 0
        _Gloss("Gloss", Range(0,1)) = 0.05
        _Metal("Metal", Range(0,1)) = 0
        _Fuzz("Fuzz rim", Range(0,2)) = 0.6
        _Wrap("Light wrap", Range(0,1)) = 0.35
        [HDR]_Emission("Emission", Color) = (0,0,0,0)
        _Flash("Hit flash", Range(0,1)) = 0
        _Sway("Sway", Float) = 0
        _Fade("Dissolve", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_Detail); SAMPLER(sampler_Detail);
        CBUFFER_START(UnityPerMaterial)
            float4 _Color, _Ink, _Top, _Emission, _Detail_ST;
            float _TopAmount, _Scale, _Bump, _UvMode, _Gloss, _Metal, _Fuzz, _Wrap, _Flash, _Sway, _Fade;
        CBUFFER_END
        struct A { float4 pos:POSITION; float3 n:NORMAL; float4 t:TANGENT; float2 uv:TEXCOORD0; float4 c:COLOR; };
        // vertex colour: rgb tint is packed as r = depth into the mass, g = brightness, b = topness, a = 1 - sway weight
        float3 SwayWS(float3 p, float w)
        {
            float g = sin(_Time.y * 1.3 + p.x * 0.7 + p.z) + 0.5 * sin(_Time.y * 2.9 + p.x * 1.9);
            p.x += g * w * _Sway * 0.12; return p;
        }
        ENDHLSL

        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma target 4.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
            struct Vy { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 n:TEXCOORD1; float4 t:TEXCOORD2; float2 uv:TEXCOORD3; float3 os:TEXCOORD4; float3 nos:TEXCOORD5; float4 c:COLOR; float fog:TEXCOORD6; };
            Vy V(A i)
            {
                Vy o; o.ws = SwayWS(TransformObjectToWorld(i.pos.xyz), 1 - i.c.a);
                o.pos = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n);
                o.t = float4(TransformObjectToWorldDir(i.t.xyz), i.t.w); o.uv = i.uv; o.c = i.c; o.nos = i.n;
                float3 sc = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
                o.os = i.pos.xyz * sc; o.fog = ComputeFogFactor(o.pos.z); return o;
            }
            void Tri(float3 p, float3 n, out float3 dn, out float2 ha)
            {
                float3 w = pow(abs(n), 4); w /= w.x + w.y + w.z;
                float4 a = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, p.zy), b = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, p.xz), c = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, p.xy);
                float2 ax = a.xy * 2 - 1, bx = b.xy * 2 - 1, cx = c.xy * 2 - 1;
                dn = float3(0, ax.y, ax.x) * w.x + float3(bx.x, 0, bx.y) * w.y + float3(cx.x, cx.y, 0) * w.z;
                ha = a.zw * w.x + b.zw * w.y + c.zw * w.z;
            }
            void Shade(Light l, float3 N, float3 Vd, float3 alb, float3 spec, float shin, inout float3 col)
            {
                float att = l.distanceAttenuation * l.shadowAttenuation;
                float nl = dot(N, l.direction);
                float d = saturate((nl + _Wrap) / (1 + _Wrap)); d *= d;
                float3 H = normalize(l.direction + Vd);
                float s = pow(saturate(dot(N, H)), shin) * (shin + 8) * 0.04 * saturate(nl * 4);
                float back = pow(saturate(1 - dot(N, Vd)), 3) * saturate(dot(-Vd, l.direction) * 0.5 + 0.6) * _Fuzz;
                col += l.color * att * (alb * d * (1 - _Metal * 0.7) + spec * s + (alb * 0.7 + 0.12) * back);
            }
            float4 F(Vy i) : SV_Target
            {
                float3 N = normalize(i.n), Vd = normalize(GetWorldSpaceViewDir(i.ws));
                float3 dn; float2 ha;
                if (_UvMode > 0.5 && _UvMode < 1.5)
                {
                    float4 d = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, i.uv * _Scale); ha = d.zw;
                    float3 T = normalize(i.t.xyz + 1e-4), B = cross(N, T);
                    dn = T * (d.x * 2 - 1) + B * (d.y * 2 - 1);
                }
                else if (_UvMode > 1.5) Tri(i.ws * _Scale, N, dn, ha);
                else { Tri(i.os * _Scale, normalize(i.nos), dn, ha); dn = TransformObjectToWorldDir(dn, false); dn /= max(length(UNITY_MATRIX_M._m00_m10_m20), 1e-3); }
                N = normalize(N + dn * _Bump);
                if (_Fade > 0) clip(ha.y * 0.5 + ha.x * 0.5 - _Fade * 1.05);

                float3 alb = _Color.rgb * i.c.g;
                alb = lerp(alb, _Top.rgb, saturate(i.c.b * _TopAmount * (0.55 + ha.y)));
                alb *= lerp(0.62, 1.22, ha.y) * lerp(1, lerp(0.55, 1.1, ha.x), saturate(_Bump));
                alb = lerp(alb, _Ink.rgb, i.c.r);
                float3 spec = lerp(0.045, alb, _Metal) * _Gloss * 3; float shin = exp2(1 + 8 * _Gloss);

                float2 suv = GetNormalizedScreenSpaceUV(i.pos);
                float ao = 1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    ao = GetScreenSpaceAmbientOcclusion(suv).indirectAmbientOcclusion;
                #endif
                float fres = pow(saturate(1 - dot(N, Vd)), 4);
                float3 col = SampleSH(N) * alb * ao;
                // cheap studio reflection for lacquer and steel
                float3 R = reflect(-Vd, N);
                float3 env = lerp(unity_AmbientGround.rgb, unity_AmbientSky.rgb * 2.2, smoothstep(-0.3, 0.6, R.y)) + smoothstep(0.72, 0.8, R.y + R.x * -0.35) * unity_AmbientSky.rgb * 3;
                col += env * lerp(0.05 + 0.6 * fres, alb * 1.2, _Metal) * _Gloss * ao;

                Light m = GetMainLight(TransformWorldToShadowCoord(i.ws)); m.color *= ao;
                Shade(m, N, Vd, alb, spec, shin, col);
                #if defined(_ADDITIONAL_LIGHTS) || defined(_FORWARD_PLUS)
                InputData inputData = (InputData)0; inputData.positionWS = i.ws; inputData.normalizedScreenSpaceUV = suv;
                uint count = GetAdditionalLightsCount();
                #if USE_FORWARD_PLUS
                for (uint di = 0; di < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); di++)
                { Light l = GetAdditionalLight(di, i.ws, half4(1,1,1,1)); Shade(l, N, Vd, alb, spec, shin, col); }
                #endif
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.ws, half4(1,1,1,1)); Shade(l, N, Vd, alb, spec, shin, col);
                LIGHT_LOOP_END
                #endif
                col += _Emission.rgb;
                col = MixFog(col, i.fog);
                col = lerp(col, float3(1.6, 1.5, 1.35), _Flash);
                return float4(col, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            float4 V(A i) : SV_POSITION
            {
                float3 p = SwayWS(TransformObjectToWorld(i.pos.xyz), 1 - i.c.a), n = TransformObjectToWorldNormal(i.n);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 L = normalize(_LightPosition - p);
                #else
                float3 L = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, L)));
            }
            float4 F() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            float4 V(A i) : SV_POSITION { return TransformWorldToHClip(SwayWS(TransformObjectToWorld(i.pos.xyz), 1 - i.c.a)); }
            float4 F() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            struct Vy { float4 pos:SV_POSITION; float3 n:TEXCOORD0; };
            Vy V(A i) { Vy o; o.pos = TransformWorldToHClip(SwayWS(TransformObjectToWorld(i.pos.xyz), 1 - i.c.a)); o.n = TransformObjectToWorldNormal(i.n); return o; }
            float4 F(Vy i) : SV_Target { return float4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
}
