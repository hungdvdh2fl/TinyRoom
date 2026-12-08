Shader "Custom/SortExpress/Vignette"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        _EdgeThickness ("Edge Thickness", Float) = 0.05
        _EdgeSmoothness ("Edge Smoothness", Range(0, 10)) = 1.7
        _CornerRadius ("Corner Radius", Float) = 0.06
        _AspectRatio ("Aspect Ratio", Float) = 0.4616601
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

            float _EdgeThickness;
            float _EdgeSmoothness;
            float _CornerRadius;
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
                float2 p = (i.uv - 0.5) * float2(_AspectRatio, 1.0);
                float2 halfSize = float2(_AspectRatio, 1.0) * 0.5;
                float r = _CornerRadius;
                float2 q = abs(p) - halfSize + r;
                float sd = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
                float edge = saturate((sd + _EdgeThickness) / max(_EdgeThickness, 0.0001));
                float a = pow(edge, max(_EdgeSmoothness, 0.01));
                fixed4 col = i.color;
                col.a *= a;
                return col;
            }
            ENDCG
        }
    }
}
