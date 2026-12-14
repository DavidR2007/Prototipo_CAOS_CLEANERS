Shader "UI/RadialCooldownRing"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Fill ("Fill", Range(0, 1)) = 1
        _InnerRadius ("Inner Radius", Range(0, 0.5)) = 0.30
        _OuterRadius ("Outer Radius", Range(0, 0.5)) = 0.42
        _EmptyAlpha ("Empty Alpha", Range(0, 1)) = 0.18
        _InnerGlowAlpha ("Inner Glow Alpha", Range(0, 1)) = 0.14
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float2 texcoord : TEXCOORD0;
                fixed4 color    : COLOR;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                float2 uv       : TEXCOORD0;
                fixed4 color    : COLOR;
            };

            fixed4 _Color;
            float _Fill;
            float _InnerRadius;
            float _OuterRadius;
            float _EmptyAlpha;
            float _InnerGlowAlpha;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(v.vertex);
                OUT.uv = v.texcoord;
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 p = IN.uv - float2(0.5, 0.5);
                float r = length(p);
                float aa = 0.012;

                float outerMask = 1.0 - smoothstep(_OuterRadius - aa, _OuterRadius + aa, r);
                float innerHole = smoothstep(_InnerRadius - aa, _InnerRadius + aa, r);
                float ringMask = outerMask * innerHole;

                // Brillo interior suave dentro del anillo principal
                float innerDisc = (1.0 - smoothstep(_InnerRadius - aa, _InnerRadius + aa, r)) * _InnerGlowAlpha;

                // Relleno radial horario empezando arriba (12 en punto)
                float ang = atan2(p.x, p.y); // 0 arriba, +PI/2 derecha, -PI/2 izquierda
                float normAng = frac(ang / 6.2831853);
                float fillMask = _Fill >= 0.999 ? 1.0 : step(normAng, _Fill);

                float ringAlpha = ringMask * lerp(_EmptyAlpha, 1.0, fillMask);
                float alpha = saturate(max(ringAlpha, innerDisc)) * IN.color.a;

                return fixed4(IN.color.rgb, alpha);
            }
            ENDCG
        }
    }
}
