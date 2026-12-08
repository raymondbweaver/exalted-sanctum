Shader "Hidden/ExaltedSanctum/Sidebar Mask"
{
    SubShader
    {
        Pass
        {
            ZWrite On
            ZTest Always
            Cull Off
            ColorMask 0

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 vert(float4 v : POSITION) : SV_POSITION { return float4(v.xy, UNITY_NEAR_CLIP_VALUE, 1.0); }
            fixed4 frag() : SV_Target { return 0; }
            ENDCG
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
