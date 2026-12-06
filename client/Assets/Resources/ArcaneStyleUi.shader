Shader "ExaltedSanctum/Arcane Style UI"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _InnerGlow ("Inner Glow (rgb, intensity)", Color) = (0,0,0,0)
        _PulseColor ("Pulse (rgb, intensity)", Color) = (0,0,0,0)
        _PulseSpeed ("Pulse Speed", Float) = 1
        _HoloColor ("Hologram (rgb, intensity)", Color) = (0,0,0,0)
        _HoloFrequency ("Hologram Frequency", Float) = 0.7
        _HoloSpeed ("Hologram Speed", Float) = 10
        _ScrollTex ("Scroller Texture", 2D) = "black" {}
        _ScrollTexSpeed ("Scroller Speed", Vector) = (0,0,0,0)
        _ScrollTexIntensity ("Scroller Intensity", Float) = 0
        _FlipbookTex ("Flipbook Texture", 2D) = "black" {}
        _FlipbookTexTint ("Flipbook Tint and Intensity", Color) = (0,0,0,0)
        _FlipbookTexInvRowSize ("Flipbook Row Size (Inverted)", Float) = 0.25
        _FlipbookFramerate ("Flipbook Framerate", Float) = 6
        _FlipbookTexInvScale ("Flipbook Scale (Inverted)", Float) = 1
        _FlipbookOffset ("Flipbook Offset", Vector) = (0,0,0,0)
        _StyleRect ("Sprite rectangle with its border, in uv", Vector) = (0,0,1,1)
        _SpriteRect ("Sprite's own rectangle, in uv", Vector) = (0,0,1,1)
        _StyleShape ("Rectangle's width over height, height in texels", Vector) = (1,12,0,0)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _ScrollTex, _FlipbookTex;
            fixed4 _Tint, _InnerGlow, _PulseColor, _HoloColor;
            float4 _ScrollTexSpeed, _FlipbookTexTint, _FlipbookOffset, _StyleRect, _SpriteRect, _StyleShape;
            float _PulseSpeed, _HoloFrequency, _HoloSpeed, _ScrollTexIntensity, _FlipbookTexInvRowSize, _FlipbookFramerate, _FlipbookTexInvScale;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata_img v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                return o;
            }

            float4 Picture(float2 uv)
            {
                float2 q = (uv - _SpriteRect.xy) / _SpriteRect.zw;
                return all(q >= 0) && all(q <= 1) ? tex2Dlod(_MainTex, float4(uv, 0, 0)) : 0;
            }

            float Shade(float2 uv)
            {
                float b = Picture(uv).a * _Tint.a * _Tint.a;
                return b * (b > 0.99 ? 1 : 0.666 * b * b);
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 tex = Picture(i.uv);
                float4 c = tex * _Tint;
                float a = c.a;
                float2 s = (i.uv - _StyleRect.xy) / _StyleRect.zw;
                float3 rgb = c.rgb * a + _InnerGlow.rgb * _InnerGlow.a * a;
                rgb += max(0, cos(_PulseSpeed * _Time.y * 6.282)) * _PulseColor.rgb * _PulseColor.a * a;
                rgb += max(0, cos(-100 * s.y * _HoloFrequency + _HoloSpeed * _Time.y) + 0.5) * _HoloColor.rgb * a * _HoloColor.a;
                s.x *= _StyleShape.x;
                float4 tile = tex2Dlod(_ScrollTex, float4(s + _Time.y * _ScrollTexSpeed.xy, 0, 0)) * (a * _ScrollTexIntensity);
                float4 o = float4(rgb + tile.rgb * tile.a, a);
                bool tall = _StyleShape.y > 24.01;
                float k = tall ? 2 : 1, m = _FlipbookTexInvScale * 1.2 * k, edge = (1 - m) * 0.5;
                float2 f = s * m + edge + float2(0, tall ? 0.5 : 0) + _FlipbookOffset.xy;
                if (f.x >= 0.01 && f.x <= 0.99 && f.y >= 0 && f.y <= 1)
                {
                    float frame = floor(_FlipbookFramerate * _Time.y);
                    float4 fb = tex2Dlod(_FlipbookTex, float4((f.x + frame) * _FlipbookTexInvRowSize, f.y, 0, 0)) * _FlipbookTexTint;
                    o += fb * ((_Tint.a - tex.a * _Tint.a) * fb.a);
                }
                float2 px = float2(length(ddx(i.uv)), length(ddy(i.uv)));
                float under = (1 - Shade(i.uv + px)) * (1 - Shade(i.uv - px)) * (1 - Shade(i.uv + float2(px.x, -px.y))) * (1 - Shade(i.uv + float2(-px.x, px.y)));
                return float4(o.rgb * o.a, 1 - (1 - o.a) * under);
            }
        ENDCG
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
