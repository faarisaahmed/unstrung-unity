// Flat colour in the sprite's own silhouette: the hit flash.
Shader "Unstrung/Flash"
{
    Properties { [PerRendererData]_MainTex("Sprite", 2D) = "white" {} _Tint("Tint", Color) = (1,.96,.88,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); CBUFFER_START(UnityPerMaterial) float4 _Tint; CBUFFER_END
            struct A { float4 p:POSITION; float2 uv:TEXCOORD0; float4 c:COLOR; }; struct W { float4 p:SV_POSITION; float2 uv:TEXCOORD0; float a:TEXCOORD1; };
            W V(A i) { W o; o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; o.a = i.c.a; return o; }
            half4 F(W i):SV_Target { half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * i.a; return half4(_Tint.rgb * a, a); }
            ENDHLSL
        }
    }
}
