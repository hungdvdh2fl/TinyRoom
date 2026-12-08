Shader "Custom/TidyRoom/CircularHighlight"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (0,0,0,1)
        _Center ("Spotlight Center", Vector) = (0.5,0.5,0,0)
        _Radius ("Radius", Float) = 0.5
        _Cutout ("Cutout Percentage", Range(0, 1)) = 0.2
        _AspectRatio ("Ratio", Range(0, 1)) = 0.2
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float4 _Center;
            float _Radius;
            float _Cutout;
            float _AspectRatio;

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
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 d = i.uv - _Center.xy;
                d.y *= max(_AspectRatio, 0.0001) > 0 ? 1.0 / max(_AspectRatio, 0.0001) : 1.0;
                float dist = length(d);
                float inner = _Radius * (1.0 - _Cutout);
                float a = smoothstep(inner, _Radius, dist);
                fixed4 col = _Color * i.color;
                col.a *= a;
                return col;
            }
            ENDCG
        }
    }
}
