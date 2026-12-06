Shader "Hidden/ExaltedSanctum/GUI Array"
{
    Properties
    {
        _MainTex ("Texture array", 2DArray) = "" {}
    }

    SubShader
    {
        Tags { "RenderType"="Overlay" }
        Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma require 2darray
            #include "UnityCG.cginc"

            struct appdata_t { float4 vertex : POSITION; fixed4 color : COLOR; float3 texcoord : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float3 texcoord : TEXCOORD0; float2 clipUV : TEXCOORD1; };

            UNITY_DECLARE_TEX2DARRAY(_MainTex);
            sampler2D _GUIClipTexture;
            uniform float4x4 unity_GUIClipTextureMatrix;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                float3 eyePos = UnityObjectToViewPos(v.vertex);
                o.clipUV = mul(unity_GUIClipTextureMatrix, float4(eyePos.xy, 0, 1.0));
                o.color = v.color;
                o.texcoord = v.texcoord;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = UNITY_SAMPLE_TEX2DARRAY(_MainTex, i.texcoord) * i.color;
                col.a *= tex2D(_GUIClipTexture, i.clipUV).a;
                return col;
            }
        ENDCG
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
