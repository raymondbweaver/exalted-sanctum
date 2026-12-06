Shader "ExaltedSanctum/Model Advance Light"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        CGINCLUDE
        #include "UnityCG.cginc"
        float4 _ModelView;
        float4 WithDepth(float4 pos, float z01)
        {
        #if defined(UNITY_REVERSED_Z)
            pos.z = (1 - z01) * pos.w;
        #else
            pos.z = lerp(UNITY_NEAR_CLIP_VALUE, 1, z01) * pos.w;
        #endif
            return pos;
        }
        ENDCG
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite On
            ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert(appdata v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                float d = dot(w - float3(_WorldSpaceCameraPos.xy, 0), _ModelView.xyz);
                o.pos = WithDepth(UnityObjectToClipPos(v.vertex), saturate(0.5 + d * 0.004));
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                return fixed4(tex2D(_MainTex, i.uv).rgb * i.color.rgb, 1);
            }
            ENDCG
        }
        Pass
        {
            Name "Z Clear"
            ColorMask 0
            Cull Off
            ZWrite On
            ZTest Always
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 vertex : POSITION) : SV_POSITION { return WithDepth(UnityObjectToClipPos(vertex), 1); }
            fixed4 frag() : SV_Target { return 0; }
            ENDCG
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
