Shader "ExaltedSanctum/Beneath"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "white" {}
        _Tint ("Colour of the deep", Color) = (0,0,0,1)
        _Depth ("Share of it", Float) = 0
        _Surface ("Share of the ground left over it", Float) = 0
        _Refract ("Waver, in tiles", Float) = 0
        _Turn ("Radians a tile", Float) = 2
        _Phase ("Where the wave is", Float) = 0
        _Blur ("Softness, in texels", Float) = 0
        _Lines ("The ground's picture, half grey where it is as bright as on the whole", 2D) = "gray" {}
        _Size ("Tiles wide and high", Vector) = (1,1,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float3 light : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float2 at : TEXCOORD1; float2 square : TEXCOORD2; float3 light : TEXCOORD3; };
            sampler2D _MainTex, _Lines;
            float4 _MainTex_TexelSize, _Size;
            fixed4 _Tint;
            float _Depth, _Surface, _Refract, _Turn, _Phase, _Blur;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                o.light = v.light;
                o.at = v.vertex.xy * _Turn;
                o.square = v.vertex.xy;
                return o;
            }

            float4 Tap(float2 uv)
            {
                float2 inside = step(0.0, uv) * step(uv, 1.0);
                float4 c = tex2Dlod(_MainTex, float4(uv, 0, 0)) * inside.x * inside.y;
                c.rgb *= c.a;
                return c;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 wave = float2(sin(i.at.y + _Phase) + 0.5 * sin(i.at.x * 0.7 - i.at.y * 1.6 - 2.0 * _Phase),
                                     sin(i.at.x + 1.3 + _Phase) + 0.5 * sin(i.at.x * 1.5 + i.at.y * 0.8 + 2.0 * _Phase));
                float2 uv = i.uv + wave * (_Refract * 0.667) / _Size.xy;
                float2 step1 = _MainTex_TexelSize.xy * _Blur;
                float4 c = Tap(uv) * 0.36 + (Tap(uv + float2(step1.x, 0)) + Tap(uv - float2(step1.x, 0)) + Tap(uv + float2(0, step1.y)) + Tap(uv - float2(0, step1.y))) * 0.16;
                float3 colour = c.rgb / max(c.a, 0.001);
                colour = lerp(colour, _Tint.rgb, _Depth);
                colour *= 1.0 + (wave.x * wave.y) * min(_Refract, 0.2) * 0.8;
                colour *= 1.0 + i.light;
                float a = c.a * i.color.a;
                colour *= lerp(1.0, 2.0 * tex2D(_Lines, i.square).rgb, _Surface);
                return fixed4(saturate(colour) * a, a);
            }
            ENDCG
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
