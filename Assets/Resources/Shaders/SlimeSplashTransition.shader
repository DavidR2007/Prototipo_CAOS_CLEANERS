Shader "UI/SlimeSplashTransition"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Progress ("Progress", Range(0, 1)) = 0
        _Aspect ("Aspect Ratio", Float) = 1.7778
        _Seed ("Random Seed", Float) = 0
        _ColorCore ("Color Core", Color) = (0.18, 0.07, 0.03, 1)
        _ColorMid ("Color Mid", Color) = (0.68, 0.19, 0.08, 1)
        _ColorRim ("Color Rim", Color) = (0.93, 0.44, 0.10, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue"="Overlay"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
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
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                float2 uv       : TEXCOORD0;
            };

            float _Progress;
            float _Aspect;
            float _Seed;
            fixed4 _ColorCore;
            fixed4 _ColorMid;
            fixed4 _ColorRim;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(v.vertex);
                OUT.uv = v.texcoord;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                if (_Progress <= 0.001) return fixed4(0, 0, 0, 0);

                float2 p = IN.uv - float2(0.5, 0.5);
                p.x *= _Aspect;

                float dist = length(p);
                float ang = atan2(p.y, p.x) + _Seed;

                // Lóbulos orgánicos de slime al expandirse desde el centro
                float lobulos =
                    0.16 * sin(ang * 5.0 + 0.7) +
                    0.11 * cos(ang * 8.0 - 1.3) +
                    0.07 * sin(ang * 13.0 + 2.1);

                // Se atenúan los lóbulos cerca de progress = 1 para garantizar cobertura total de esquinas
                float factorLobulo = (1.0 - smoothstep(0.65, 0.98, _Progress));
                float radioMax = length(float2(_Aspect * 0.5, 0.5)) + 0.25;
                float radioActual = _Progress * radioMax + lobulos * factorLobulo * _Progress;

                // Gotitas satélite alrededor del borde
                float angGotas = ang * 7.0;
                float celda = frac(angGotas / 6.283185) - 0.5;
                float radioGota = radioActual + 0.10 * factorLobulo;
                float distGota = length(float2(celda * 0.35, dist - radioGota));
                float gota = 1.0 - smoothstep(0.03, 0.055, distGota);

                float borde = radioActual - dist;
                float aa = 0.015;
                float mask = saturate(max(smoothstep(-aa, aa, borde), gota * _Progress));

                if (mask <= 0.001) return fixed4(0, 0, 0, 0);

                // Degradado estilo cartoon Chaos Cleaners (centro oscuro, borde rojo-naranja)
                float tBorde = saturate(1.0 - borde / max(0.08, radioActual * 0.45));
                fixed3 col = lerp(_ColorCore.rgb, _ColorMid.rgb, smoothstep(0.15, 0.65, tBorde));
                col = lerp(col, _ColorRim.rgb, smoothstep(0.68, 0.96, tBorde));

                // Pequeño brillo cartoon en el borde del slime
                float brillo = smoothstep(0.86, 0.94, tBorde) * (1.0 - smoothstep(0.95, 1.0, tBorde));
                col += fixed3(0.18, 0.12, 0.05) * brillo;

                return fixed4(col, mask);
            }
            ENDCG
        }
    }
}
