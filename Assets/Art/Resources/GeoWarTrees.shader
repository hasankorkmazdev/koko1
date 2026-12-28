// Haritaya konan görseller: ağaç grupları ve barajlar. Her biri tek bir görseldir, boyu zooma göre ayarlanır.
// TEXCOORD0: xy karenin köşesi (x -0,5..0,5, y 0..1), z ağaç türü (0 iğne yapraklı, 1 geniş yapraklı).
Shader "GeoWar/Trees"
{
    Properties
    {
        _ConiferTex ("Conifer", 2D) = "white" {}
        _BroadleafTex ("Broadleaf", 2D) = "white" {}
        _TreeSize ("Tree Size", Float) = 1
        _Opacity ("Opacity", Float) = 1

        // Görselin haritadaki noktaya basan yüksekliği: 0 dibi, 0,5 ortası.
        _Anchor ("Anchor", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _ConiferTex;
            sampler2D _BroadleafTex;
            float _TreeSize;
            half _Opacity;
            float _Anchor;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 corner : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v.vertex.xy += (v.corner.xy - float2(0, _Anchor)) * _TreeSize;

                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = float3(v.corner.x + 0.5, v.corner.y, v.corner.z);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 color = lerp(tex2D(_ConiferTex, i.uv.xy), tex2D(_BroadleafTex, i.uv.xy), i.uv.z);
                color.a *= _Opacity;
                return color;
            }
            ENDCG
        }
    }
}
