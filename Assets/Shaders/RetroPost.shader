// PS1-фільтр на весь екран (URP Full Screen Pass Renderer Feature):
//  - низька віртуальна роздільність (великі пікселі);
//  - обмежена кількість кольорів на канал (як 15-бітний колір PS1);
//  - упорядкований dithering 4×4 (матриця Байєра), що ховає смуги від квантування.
// Параметри — глобальні (керує ними RetroFilter), щоб вмикати/вимикати без зміни ассетів.
// _RetroAmount = 0 — фільтр вимкнено (картинка проходить без змін).
Shader "Hidden/Retro/PS1Post"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always

        Pass
        {
            Name "PS1Post"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _RetroAmount;       // 0 — вимкнено, 1 — увімкнено
            float _RetroResolution;   // віртуальна висота кадру в пікселях (напр. 240)
            float _RetroColorLevels;  // рівнів на канал (32 = 5 біт, як у PS1)
            float _RetroDither;       // сила dithering 0..1

            static const float Bayer4x4[16] =
            {
                 0,  8,  2, 10,
                12,  4, 14,  6,
                 3, 11,  1,  9,
                15,  7, 13,  5
            };

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;

                if (_RetroAmount < 0.5)
                    return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                // великі «пікселі»: беремо колір з центру віртуального пікселя
                float2 screen = _ScreenParams.xy;
                float pixel = max(1.0, screen.y / max(_RetroResolution, 1.0));
                float2 virtualPixel = floor(uv * screen / pixel);
                float2 snappedUV = (virtualPixel + 0.5) * pixel / screen;
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, snappedUV);

                // квантування в гамма-просторі + dithering
                float levels = max(_RetroColorLevels, 2.0) - 1.0;
                int index = ((int)virtualPixel.x & 3) + (((int)virtualPixel.y & 3) << 2);
                float threshold = (Bayer4x4[index] / 16.0 - 0.5) * _RetroDither;

                float3 gamma = LinearToSRGB(saturate(color.rgb));
                gamma = floor(saturate(gamma + threshold / levels) * levels + 0.5) / levels;
                color.rgb = SRGBToLinear(gamma);
                return color;
            }
            ENDHLSL
        }
    }
}
