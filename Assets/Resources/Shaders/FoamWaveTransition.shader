Shader "UI/FoamWaveTransition"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Progress ("Progress", Range(0, 1)) = 0
        _Aspect ("Aspect Ratio", Float) = 1.7778
        _Seed ("Random Seed", Float) = 0
        _ColorFoamLight ("Color Foam Light", Color) = (0.98, 0.995, 1.0, 1)
        _ColorFoamMid ("Color Foam Mid", Color) = (0.76, 0.92, 1.0, 1)
        _ColorFoamDeep ("Color Foam Deep", Color) = (0.42, 0.76, 0.95, 1)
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
            fixed4 _ColorFoamLight;
            fixed4 _ColorFoamMid;
            fixed4 _ColorFoamDeep;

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

                float2 uv = IN.uv;
                float x = uv.x * _Aspect;

                float nivelBase = _Progress * 1.26 - 0.13;
                float ola1 = abs(sin(x * 4.5 + _Seed)) * 0.07;
                float ola2 = abs(cos(x * 8.5 - _Seed * 1.3)) * 0.04;
                float ola3 = abs(sin(x * 15.0 + _Seed * 0.7)) * 0.02;

                float factorCresta = 1.0 - smoothstep(0.82, 0.99, _Progress);
                float alturaCresta = nivelBase + (ola1 + ola2 + ola3) * factorCresta;

                float dist = alturaCresta - uv.y;
                float mask = smoothstep(-0.015, 0.015, dist);
                if (mask <= 0.001) return fixed4(0, 0, 0, 0);

                float profundidad = saturate(dist * 1.9);
                fixed3 col = lerp(_ColorFoamLight.rgb, _ColorFoamMid.rgb, smoothstep(0.03, 0.35, profundidad));
                col = lerp(col, _ColorFoamDeep.rgb, smoothstep(0.35, 0.95, profundidad));

                return fixed4(col, mask);
            }
            ENDCG
        }
    }
}
