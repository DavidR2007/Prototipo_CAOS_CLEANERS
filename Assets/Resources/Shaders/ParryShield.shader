Shader "FX/ParryShield"
{
    Properties
    {
        _Color ("Color", Color) = (0.18, 0.84, 1.0, 0.45)
        _RimColor ("Rim Color", Color) = (0.75, 0.98, 1.0, 0.95)
        _RimPower ("Rim Power", Range(0.5, 6.0)) = 2.2
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            fixed4 _RimColor;
            float _RimPower;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = normalize(_WorldSpaceCameraPos - worldPos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.worldNormal);
                float3 v = normalize(i.viewDir);
                float fresnel = pow(1.0 - saturate(dot(n, v)), _RimPower);
                fixed4 col = lerp(_Color, _RimColor, fresnel);
                col.a = saturate(lerp(_Color.a, _RimColor.a, fresnel));
                return col;
            }
            ENDCG
        }
    }
}
