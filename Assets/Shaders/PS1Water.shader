// Вода в стилі PS1 (URP): хвилі в вершинному шейдері + два шари текстури, що пливуть у різні боки.
//  - вершини моря коливаються сумою двох синусоїд (різні напрямки, довжини й швидкості);
//  - нормаль рахується з похідних хвиль — освітлення «грає» на гребенях;
//  - як і Retro/PS1 Lit: «тремтіння» вершин, афінні текстури, туман (глобальні параметри RetroFilter).
// Потребує дрібної сітки (див. ArenaBackdrop.WaterMesh).
Shader "Retro/PS1 Water"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        _WaveAmplitude ("Wave Amplitude", Float) = 0.12
        _WaveLength ("Wave Length", Float) = 9
        _WaveSpeed ("Wave Speed", Float) = 1.1
        _ScrollA ("Scroll Layer A (xy)", Vector) = (0.035, 0.018, 0, 0)
        _ScrollB ("Scroll Layer B (xy)", Vector) = (-0.022, 0.03, 0, 0)
        _LayerBScale ("Layer B Scale", Float) = 1.37
        _Sparkle ("Sparkle", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _EmissionColor;
            float _WaveAmplitude;
            float _WaveLength;
            float _WaveSpeed;
            float4 _ScrollA;
            float4 _ScrollB;
            float _LayerBScale;
            half _Sparkle;
        CBUFFER_END

        float _PS1SnapResolution;
        float _PS1Affine;

        float4 SnapVertex(float4 positionCS)
        {
            if (_PS1SnapResolution <= 0.0) return positionCS;
            float2 grid = float2(_PS1SnapResolution * _ScreenParams.x / _ScreenParams.y, _PS1SnapResolution) * 0.5;
            float2 ndc = positionCS.xy / positionCS.w;
            ndc = round(ndc * grid) / grid;
            positionCS.xy = ndc * positionCS.w;
            return positionCS;
        }

        // висота хвиль у точці світу та її градієнт (для нормалі)
        float Waves(float2 xz, out float2 gradient)
        {
            float k = 6.2831853 / max(_WaveLength, 0.1);
            float t = _Time.y * _WaveSpeed;
            float2 d1 = normalize(float2(1.0, 0.35));
            float2 d2 = normalize(float2(-0.45, 1.0));
            float p1 = dot(xz, d1) * k + t;
            float p2 = dot(xz, d2) * k * 1.63 + t * 1.27;
            float a2 = _WaveAmplitude * 0.55;
            gradient = d1 * (_WaveAmplitude * k * cos(p1)) + d2 * (a2 * k * 1.63 * cos(p2));
            return _WaveAmplitude * sin(p1) + a2 * sin(p2);
        }

        float3 DisplaceWS(float3 positionWS, out float3 normalWS)
        {
            float2 gradient;
            positionWS.y += Waves(positionWS.xz, gradient);
            normalWS = normalize(float3(-gradient.x, 1.0, -gradient.y));
            return positionWS;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                noperspective float2 uvAffine : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
                float fogFactor : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 normalWS;
                o.positionWS = DisplaceWS(TransformObjectToWorld(input.positionOS.xyz), normalWS);
                o.positionCS = SnapVertex(TransformWorldToHClip(o.positionWS));
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.uvAffine = o.uv;
                o.normalWS = normalWS;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = lerp(input.uv, input.uvAffine, _PS1Affine);
                float t = _Time.y;
                half3 layerA = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv + _ScrollA.xy * t).rgb;
                half3 layerB = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv * _LayerBScale + _ScrollB.xy * t).rgb;
                half3 albedo = (layerA * 0.6 + layerB * 0.4) * _BaseColor.rgb;
                // відблиски там, де світлі смуги обох шарів збігаються
                half sparkle = saturate((min(Luminance(layerA), Luminance(layerB)) - 0.55) * 4.0) * _Sparkle;

                float3 normal = normalize(input.normalWS);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half ndl = saturate(dot(normal, mainLight.direction));
                half3 direct = mainLight.color * ndl * mainLight.shadowAttenuation;
                half3 color = albedo * (direct + SampleSH(normal)) + _EmissionColor.rgb + sparkle;
                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            float4 DepthVert(float4 positionOS : POSITION) : SV_POSITION
            {
                float3 normalWS;
                float3 positionWS = DisplaceWS(TransformObjectToWorld(positionOS.xyz), normalWS);
                return SnapVertex(TransformWorldToHClip(positionWS));
            }

            half DepthFrag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
