Shader "ExaltedSanctum/Animated Ground"
{
    Properties
    {
        [PerRendererData] _MainTex ("Picture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _AnimOffsets[64];

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 offset : TEXCOORD1; fixed3 tint : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv * float2(5, 1);
                o.offset = _AnimOffsets[(int)(v.color.a * 255 + 0.5)].xy;
                o.tint = v.color.rgb;
                return o;
            }

            fixed4 Block(float2 p, float block)
            {
                float n = _MainTex_TexelSize.w;
                float2 t = clamp(floor(p * n), 0, n - 1) + 0.5;
                return tex2D(_MainTex, float2((block * n + t.x) * _MainTex_TexelSize.x, t.y * _MainTex_TexelSize.y));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = saturate(i.uv);
                float2 moved = frac(uv + float2(i.offset.x, -i.offset.y));
                fixed4 own = Block(moved, 0);
                fixed4 w = Block(uv, 3);
                fixed3 c = own.rgb * w.r + Block(moved, 1).rgb * w.g + Block(moved, 2).rgb * w.b + Block(uv, 4).rgb;
                return fixed4(c * i.tint * own.a, own.a);
            }
            ENDCG
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
