Shader "ExaltedSanctum/Sprite Outline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TexelScale ("Texture texels per sprite texel", Float) = 1
        _OutlineColor ("Outline Color", Color) = (0,0,0,0.8)
        _OutlineColor2 ("Second Outline Color", Color) = (1,1,1,0)
        _GlowColor ("Glow Color", Color) = (0,0,0,1)
        _GlowSize ("Glow Size", Float) = 0.3
        _GlowStrength ("Glow Strength", Float) = 2.4
        _GlowAlpha ("Glow Alpha", Float) = 0.3
        _FlashColor ("Flash Color", Color) = (1,1,1,1)
        _FlashAmount ("Flash Amount", Range(0,1)) = 0
        _Greyscale ("Greyscale", Float) = 0
        _InnerGlow ("Inner Glow (rgb, intensity)", Color) = (0,0,0,0)
        _PulseColor ("Pulse (rgb, intensity)", Color) = (0,0,0,0)
        _PulseSpeed ("Pulse Speed", Float) = 1
        _HoloColor ("Hologram (rgb, intensity)", Color) = (0,0,0,0)
        _HoloFrequency ("Hologram Frequency", Float) = 0.7
        _HoloSpeed ("Hologram Speed", Float) = 10
        [PerRendererData] _ScrollTex ("Scroller Texture", 2D) = "black" {}
        _ScrollTexSpeed ("Scroller Speed", Vector) = (0,0,0,0)
        _ScrollTexIntensity ("Scroller Intensity", Float) = 0
        [PerRendererData] _FlipbookTex ("Flipbook Texture", 2D) = "black" {}
        _FlipbookTexTint ("Flipbook Tint and Intensity", Color) = (0,0,0,0)
        _FlipbookTexInvRowSize ("Flipbook Row Size (Inverted)", Float) = 0.25
        _FlipbookFramerate ("Flipbook Framerate", Float) = 6
        _FlipbookTexInvScale ("Flipbook Scale (Inverted)", Float) = 1
        _FlipbookOffset ("Flipbook Offset", Vector) = (0,0,0,0)
        _StyleRect ("Sprite rectangle with its border, in uv", Vector) = (0,0,1,1)
        _StyleShape ("Rectangle's width over height, height in texels", Vector) = (1,12,0,0)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile __ ROTMG_NO_SHADOW
            #include "UnitySprites.cginc"

            float4 _MainTex_TexelSize;
            float _TexelScale;
            fixed4 _OutlineColor, _OutlineColor2, _GlowColor, _FlashColor;
            sampler2D _NoiseTex;
            float _GlowSize, _GlowStrength, _GlowAlpha, _FlashAmount, _Greyscale;
            fixed4 _InnerGlow, _PulseColor, _HoloColor;
            float _PulseSpeed, _HoloFrequency, _HoloSpeed;
            float _SpriteOutlinePixels;
            sampler2D _ScrollTex, _FlipbookTex;
            float4 _ScrollTexSpeed, _FlipbookTexTint, _FlipbookOffset, _StyleRect, _StyleShape;
            float _ScrollTexIntensity, _FlipbookTexInvRowSize, _FlipbookFramerate, _FlipbookTexInvScale;
            float4 _ShotBand;

            static const float GlowWeights[7] = { 0.056991, 0.056413, 0.054712, 0.051991, 0.048407, 0.044159, 0.039471 };

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 uv = IN.texcoord;
                float2 px = float2(length(ddx(uv)), length(ddy(uv)));
                float4 tex = tex2D(_MainTex, uv);
                float va = IN.color.a;
                float4 c = tex * IN.color;
                c.rgb *= c.a;
                bool plain = _TexelScale == 1 && _MainTex_TexelSize.z == _ShotBand.x && _MainTex_TexelSize.w == _ShotBand.y && uv.y * _ShotBand.y < _ShotBand.z;
                if (_Greyscale > 0.5) c.rgb = dot(c.rgb, float3(0.3, 0.59, 0.11));

                float2 d = px * _SpriteOutlinePixels;
                float o = max(max(tex2D(_MainTex, uv + d).a, tex2D(_MainTex, uv - d).a),
                              max(tex2D(_MainTex, uv + float2(d.x, -d.y)).a, tex2D(_MainTex, uv + float2(-d.x, d.y)).a));
                o *= plain ? 0 : va - tex.a * va;
                c += _OutlineColor * _OutlineColor.a * o;

                [branch] if (!plain && _OutlineColor2.a > 0 && c.a < _OutlineColor.a)
                {
                    float rem = va - c.a;
                    float2 d2 = 2 * d;
                    float4 t0 = tex2D(_MainTex, uv + float2(d2.x, -d2.y)); t0 *= t0.a;
                    float4 t1 = tex2D(_MainTex, uv - d2); t1 *= t1.a;
                    float4 t2 = tex2D(_MainTex, uv + d2); t2 *= t2.a;
                    float4 t3 = tex2D(_MainTex, uv + float2(-d2.x, d2.y)); t3 *= t3.a;
                    float4 m = max(max(t0, t1), max(t2, t3));
                    float lum = dot(m.rgb, float3(0.222, 0.707, 0.071));
                    float w = rem * m.a * _OutlineColor2.a;
                    float4 col = float4(_OutlineColor2.rgb + 0.5 * rem * lum, _OutlineColor2.a + 1);
                    float4 p = IN.vertex;
                    float2 nuv = (0.5 * float2(p.x, p.y * _ProjectionParams.x) + 0.5 * p.w) / p.w * 0.01 + 2 * _Time.x;
                    c += w * col * saturate(tex2D(_NoiseTex, nuv) + 0.1);
                    c = saturate(c);
                }

                float own = tex.a * va;
                float pulse = max(0, cos(_Time.y * _PulseSpeed * 6.2831853));
                float up = (uv.y - _StyleRect.y) / _StyleRect.w;
                float bands = max(0, cos(-100 * up * _HoloFrequency + _Time.y * _HoloSpeed) + 0.5);
                c.rgb += own * (_InnerGlow.rgb * _InnerGlow.a + _PulseColor.rgb * _PulseColor.a * pulse + _HoloColor.rgb * _HoloColor.a * bands);

                [branch] if (_ScrollTexIntensity > 0 || _FlipbookTexTint.a > 0)
                {
                    float2 s = (uv - _StyleRect.xy) / _StyleRect.zw;
                    s.x *= _StyleShape.x;
                    float4 tile = tex2Dlod(_ScrollTex, float4(s + _Time.y * _ScrollTexSpeed.xy, 0, 0)) * (own * _ScrollTexIntensity);
                    c.rgb += tile.rgb * tile.a;
                    bool tall = _StyleShape.y > 16.01;
                    float k = tall ? 2 : 1, m = _FlipbookTexInvScale * 0.7 * k, edge = (1 - m) * 0.5;
                    float2 f = s * m + edge + float2(0, (tall ? 0.35 : 0) + 0.7 * _FlipbookOffset.y);
                    if (f.x >= 0.01 && f.x <= 0.99 && f.y >= 0 && f.y <= 1)
                    {
                        float frame = floor(_FlipbookFramerate * _Time.y);
                        float4 fb = tex2Dlod(_FlipbookTex, float4((f.x + frame) * _FlipbookTexInvRowSize, f.y, 0, 0)) * _FlipbookTexTint;
                        c += fb * (saturate(va - c.a) * fb.a);
                    }
                }

                c.rgb = lerp(c.rgb, _FlashColor.rgb * c.a, _FlashAmount) + _FlashAmount * o * _FlashColor.rgb * 0.5;

            #ifndef ROTMG_NO_SHADOW
                [branch] if (c.a < 1 && !plain)
                {
                    float2 t = uv * _MainTex_TexelSize.zw / _TexelScale;
                    float2 lo = floor(t - 6 * _GlowSize);
                    float wx[5] = { 0, 0, 0, 0, 0 }, wy[5] = { 0, 0, 0, 0, 0 };
                    [unroll] for (int i = -6; i <= 6; i++)
                    {
                        float2 bin = floor(t + i * _GlowSize) - lo;
                        [unroll] for (int b = 0; b < 5; b++)
                        {
                            wx[b] += bin.x == b ? GlowWeights[abs(i)] : 0;
                            wy[b] += bin.y == b ? GlowWeights[abs(i)] : 0;
                        }
                    }
                    float2 texel = _MainTex_TexelSize.xy * _TexelScale;
                    float sum = 0;
                    [unroll] for (int y = 0; y < 5; y++)
                        [unroll] for (int x = 0; x < 5; x++)
                            sum += wx[x] * wy[y] * tex2Dlod(_MainTex, float4((lo + float2(x, y) + 0.5) * texel, 0, 0)).a;
                    float g = saturate((va - c.a) * sum * _GlowStrength * _GlowStrength) * _GlowAlpha * _GlowColor.a;
                    c += float4(_GlowColor.rgb * g, g);
                }
            #endif
                return c;
            }
        ENDCG
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
