// Harita dolgusu. Uzakta ülke rengi; yakında bütün ülkelerde ortak toprak rengi, sınır boyunca ülke renginde bant.
// Üstünde orman tonu ve arazi gölgesi vardır; ışık hesabı yoktur, hazır görselden okunurlar.
// Köşe renginin alfası: 1 ise renk her zoomda aynen boyanır (seçim, sıralama görünümü), değilse şehrin isyancı siyahına karışma payıdır.
Shader "GeoWar/VertexColor"
{
    Properties
    {
        // Gri görsel: orta gri düz arazi, koyusu gölge, açığı ışık alan yamaç.
        _ReliefTex ("Relief", 2D) = "gray" {}
        _ReliefStrength ("Relief Strength", Float) = 0

        // Siyah görsel: ormansız, beyaz: sık orman. Arazi gölgesiyle aynı alanı kaplar.
        _ForestTex ("Forest", 2D) = "black" {}
        _ForestColor ("Forest Color", Color) = (0, 0, 0, 1)
        _ForestStrength ("Forest Strength", Float) = 0

        _GroundColor ("Ground Color", Color) = (0.5, 0.5, 0.5, 1)
        _RebelColor ("Rebel Color", Color) = (0, 0, 0, 1)
        _CountryMix ("Country Mix", Float) = 1

        // Ülke sınırına uzaklık; bant genişliği bu görselin en büyük uzaklığına oranla verilir.
        _BorderTex ("Border Distance", 2D) = "white" {}
        _BandWidth ("Band Width", Float) = 0.5
        _BandStrength ("Band Strength", Float) = 0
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
            sampler2D _ForestTex;
            fixed4 _ForestColor;
            half _ForestStrength;
            fixed4 _GroundColor;
            fixed4 _RebelColor;
            half _CountryMix;
            sampler2D _BorderTex;
            half _BandWidth;
            half _BandStrength;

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
                half forest = tex2D(_ForestTex, i.uv).r * _ForestStrength;
                half band = (1.0 - smoothstep(0.0, _BandWidth, tex2D(_BorderTex, i.uv).r)) * _BandStrength;
                half isSolid = step(0.9, i.color.a);
                half unrest = i.color.a * (1.0 - isSolid);
                fixed4 color = fixed4(lerp(_GroundColor.rgb, i.color.rgb, max(isSolid, max(_CountryMix, band))), 1.0);
                color.rgb = lerp(color.rgb, _ForestColor.rgb, forest);
                color.rgb = lerp(color.rgb, _RebelColor.rgb, unrest);
                color.rgb *= 1.0 + slope * _ReliefStrength;
                return color;
            }
            ENDCG
        }
    }
}
