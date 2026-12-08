Shader "Custom/URP/TimerSignedDistanceProgressShader"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TrackColor ("Track Color", Color) = (0.2,0.25,0.3,1)
        _FillColor ("Fill Color", Color) = (1,1,1,1)
        _FillTex ("Fill Texture", 2D) = "white" {}
        _Progress ("Progress (0-1)", Range(0, 1)) = 0.5
        _HalfWidthOuter ("Half Width Outer", Float) = 3
        _HalfHeightOuter ("Half Height Outer", Float) = 0.7
        _OuterRadius ("Outer Radius", Float) = 0.5
        _HalfWidthInner ("Half Width Inner", Float) = 3
        _HalfHeightInner ("Half Height Inner", Float) = 1
        _InnerRadius ("Inner Radius", Float) = 0.35
        _Feather ("Edge Feather", Range(0, 0.1)) = 0.02
        _UseFillTexture ("Use Fill Texture", Float) = 1
        _RingAspect ("Ring Aspect", Float) = 2.227
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _FillTex;
            float4 _FillTex_ST;
            fixed4 _Color;
            fixed4 _TrackColor;
            fixed4 _FillColor;
            float _Progress;
            float _HalfWidthOuter;
            float _HalfHeightOuter;
            float _OuterRadius;
            float _HalfWidthInner;
            float _HalfHeightInner;
            float _InnerRadius;
            float _Feather;
            float _UseFillTexture;
            float _RingAspect;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float RoundedBox(float2 p, float2 halfSize, float radius)
            {
                radius = min(radius, min(halfSize.x, halfSize.y));
                float2 q = abs(p) - halfSize + radius;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 t = i.uv * _FillTex_ST.xy + _FillTex_ST.zw;
                if (t.x < 0.0 || t.x > 1.0 || t.y < 0.0 || t.y > 1.0)
                {
                    return fixed4(0, 0, 0, 0);
                }
                fixed4 ring = tex2D(_FillTex, t);
                float2 halfSize = float2(0.5 * _RingAspect, 0.5);
                float2 p = (t - 0.5) * float2(_RingAspect, 1.0);
                float s = max(abs(p.x) / halfSize.x, abs(p.y) / halfSize.y);
                float2 q = p / max(s, 0.0001);
                float w = halfSize.x;
                float h = halfSize.y;
                float d;
                if (q.y >= h - 0.0001 && q.x >= 0.0)
                {
                    d = q.x;
                }
                else if (q.x >= w - 0.0001)
                {
                    d = w + (h - q.y);
                }
                else if (q.y <= -h + 0.0001)
                {
                    d = w + 2.0 * h + (w - q.x);
                }
                else if (q.x <= -w + 0.0001)
                {
                    d = 3.0 * w + 2.0 * h + (q.y + h);
                }
                else
                {
                    d = 3.0 * w + 4.0 * h + (q.x + w);
                }
                float perimeter = 4.0 * w + 4.0 * h;
                float along = d / perimeter;
                float remaining = 1.0 - saturate(_Progress);
                float edge = max(_Feather, 0.002);
                float fillMask = smoothstep(remaining - edge, remaining + edge, along);
                if (_Progress >= 0.9999) fillMask = 1.0;
                if (_Progress <= 0.0001) fillMask = 0.0;
                fixed4 fill = _FillColor * ring;
                fill.a = ring.a * fillMask;
                return fill * i.color;
            }
            ENDCG
        }
    }
}
