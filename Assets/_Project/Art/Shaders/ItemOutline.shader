Shader "TinyRoom/ItemOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _OutlineColor ("Outline Color", Color) = (1, 0.8, 0.1, 1)
        _GlowColor ("Glow Color", Color) = (1, 0.9, 0.35, 0.85)
        _OutlineWidth ("Outline Width (screen px)", Float) = 7
        _GlowWidth ("Glow Width (screen px)", Float) = 10
        _OutlineAlpha ("Outline Alpha", Range(0, 1)) = 1
        _PixelsPerUnit ("Sprite Pixels Per Unit", Float) = 100
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "False"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_TexelSize;
                half4 _OutlineColor;
                half4 _GlowColor;
                float _OutlineWidth;
                float _GlowWidth;
                half _OutlineAlpha;
                float _PixelsPerUnit;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float4 radius : TEXCOORD1;
            };

            static const float2 Directions[16] =
            {
                float2(1.0000, 0.0000), float2(0.9239, 0.3827), float2(0.7071, 0.7071), float2(0.3827, 0.9239), float2(0.0000, 1.0000), float2(-0.3827, 0.9239), float2(-0.7071, 0.7071), float2(-0.9239, 0.3827), float2(-1.0000, 0.0000), float2(-0.9239, -0.3827), float2(-0.7071, -0.7071), float2(-0.3827, -0.9239), float2(-0.0000, -1.0000), float2(0.3827, -0.9239), float2(0.7071, -0.7071), float2(0.9239, -0.3827)
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float scaleX = max(length(UNITY_MATRIX_M._m00_m10_m20), 1e-5);
                float scaleY = max(length(UNITY_MATRIX_M._m01_m11_m21), 1e-5);
                float worldPerPixel = unity_OrthoParams.y * 2.0 / _ScreenParams.y;
                float2 toObject = worldPerPixel / float2(scaleX, scaleY);
                float2 uvPerObject = _PixelsPerUnit * _MainTex_TexelSize.xy;
                float2 expand = (_OutlineWidth + _GlowWidth) * toObject;
                float2 dir = sign(input.uv - 0.5);

                float3 positionOS = input.positionOS.xyz;
                positionOS.xy += dir * expand;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.uv = input.uv + dir * expand * uvPerObject;
                output.color = input.color;
                output.radius.xy = _OutlineWidth * toObject * uvPerObject;
                output.radius.zw = (_OutlineWidth + _GlowWidth) * toObject * uvPerObject;
                return output;
            }

            half SampleAlpha(float2 uv)
            {
                float2 inside = step(0.0, uv) * step(uv, 1.0);
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a * inside.x * inside.y;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 inside = step(0.0, input.uv) * step(input.uv, 1.0);
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                sprite.a *= inside.x * inside.y;

                half outline = 0;
                half glow = 0;
                [unroll]
                for (int i = 0; i < 16; i++)
                {
                    float2 d = Directions[i];
                    outline = max(outline, SampleAlpha(input.uv + d * input.radius.xy));
                    outline = max(outline, SampleAlpha(input.uv + d * input.radius.xy * 0.55));
                    glow += SampleAlpha(input.uv + d * input.radius.zw);
                }
                glow = saturate(glow / 8.0);

                half underAlpha = max(outline, glow * _GlowColor.a) * _OutlineAlpha;
                half3 underColor = lerp(_GlowColor.rgb, _OutlineColor.rgb, outline);

                half4 result;
                result.rgb = lerp(underColor, sprite.rgb, sprite.a);
                result.a = sprite.a + underAlpha * (1.0 - sprite.a);
                return result;
            }
            ENDHLSL
        }
    }
}
