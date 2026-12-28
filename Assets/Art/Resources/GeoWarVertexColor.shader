// Harita dolgusu: köşe rengi ve üstünde hafif arazi gölgesi. Işık hesabı yoktur, gölge hazır görselden okunur.
Shader "GeoWar/VertexColor"
{
    Properties
    {
        // Gri görsel: orta gri düz arazi, koyusu gölge, açığı ışık alan yamaç.
        _ReliefTex ("Relief", 2D) = "gray" {}
        _ReliefStrength ("Relief Strength", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _ReliefTex;
            float4 _ReliefTex_ST;
            half _ReliefStrength;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = TRANSFORM_TEX(v.vertex.xy, _ReliefTex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                half slope = tex2D(_ReliefTex, i.uv).r * 2.0 - 1.0;
                fixed4 color = i.color;
                color.rgb *= 1.0 + slope * _ReliefStrength;
                return color;
            }
            ENDCG
        }
    }
}
