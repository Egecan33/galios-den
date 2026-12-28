// The heir's eyes over the finished picture, world and interface together.
// The frame is copied once it is complete and drawn back through pass 1:
// Colorblind takes the colour out, Nearsighted mixes in a blurred copy,
// Night-Blind darkens the edges and Topsy-Turvy turns the whole picture
// half round. Pass 0 is one direction of the blur, run twice on a smaller
// copy. Passes 2 and 3 are run once, to learn which way up the platform
// hands the copy over. It sits in Resources so WebGL builds always include it.
Shader "Hidden/GaliosDen/Senses"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _BlurTex ("Blurred source", 2D) = "black" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    // Full precision for the coordinates: the interface's small text goes through here on tall phone screens.
    struct v2f
    {
        float4 pos : SV_POSITION;
        float2 uv : TEXCOORD0;
    };

    v2f vert (appdata_img v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.texcoord;
        return o;
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        // 0: one direction of a nine-tap Gaussian, as five bilinear fetches.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            sampler2D _MainTex;
            float4 _Step;

            half4 frag (v2f i) : SV_Target
            {
                float2 inner = _Step.xy * 1.3846153846;
                float2 outer = _Step.xy * 3.2307692308;
                half4 c = tex2D(_MainTex, i.uv) * 0.2270270270;
                c += (tex2D(_MainTex, i.uv + inner) + tex2D(_MainTex, i.uv - inner)) * 0.3162162162;
                c += (tex2D(_MainTex, i.uv + outer) + tex2D(_MainTex, i.uv - outer)) * 0.0702702703;
                return c;
            }
            ENDCG
        }

        // 1: the picture as the heir sees it.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            sampler2D _MainTex;
            sampler2D _BlurTex;
            float4 _Sense; // x: grey, y: share of the blurred copy, z: edge darkness, w: 1 when the copy is stored upside down
            float4 _Turn;  // x: cos, y: sin of the turn, z: width over height, w: the picture's width over that of the 9:16 column the eyes are set for (1 on a phone)

            half4 frag (v2f i) : SV_Target
            {
                // Turned about the middle of the screen; half a turn is exactly 1 - uv, so nothing is resampled.
                float2 p = (i.uv - 0.5) * float2(_Turn.z, 1.0);
                p = float2(_Turn.x * p.x - _Turn.y * p.y, _Turn.y * p.x + _Turn.x * p.y);
                float2 uv = p / float2(_Turn.z, 1.0) + 0.5;
                float shown = step(0.0, uv.x) * step(uv.x, 1.0) * step(0.0, uv.y) * step(uv.y, 1.0);
                uv.y = lerp(uv.y, 1.0 - uv.y, _Sense.w);

                half4 c = tex2D(_MainTex, uv);
                if (_Sense.y > 0.001)
                {
                    c.rgb = lerp(c.rgb, tex2D(_BlurTex, uv).rgb, _Sense.y);
                }

                half grey = dot(c.rgb, half3(0.3, 0.59, 0.11));
                c.rgb = lerp(c.rgb, half3(grey, grey, grey), _Sense.x);

                // The dark is on the screen's edges, whichever way up the picture is. On a wide window it closes in on
                // the interface's column as it does on a phone, and the sides are dark: a big screen is no cure.
                float2 d = (i.uv - 0.5) * float2(1.15 * _Turn.w, 0.95);
                half rim = smoothstep(0.22, 0.72, length(d));
                c.rgb *= (1.0 - _Sense.z * rim) * shown;
                c.a = 1.0;
                return c;
            }
            ENDCG
        }

        // 2: a small block in the corner where uv is zero; every other pixel is left alone.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            float4 _Mark;

            float4 frag (v2f i) : SV_Target
            {
                clip(min(_Mark.x - i.uv.x, _Mark.y - i.uv.y));
                return float4(1.0, 0.0, 1.0, 1.0);
            }
            ENDCG
        }

        // 3: where that block ended up in the copy: red for the low corner, green for the high one.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            sampler2D _MainTex;
            float4 _Mark;

            // Plain floats here: the GLES3 compiler rejects half-precision compares in this pass.
            float IsMark (float3 c)
            {
                return (c.r > 0.9 && c.g < 0.1 && c.b > 0.9) ? 1.0 : 0.0;
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 below = tex2D(_MainTex, _Mark.xy * 0.5).rgb;
                float3 above = tex2D(_MainTex, float2(_Mark.x * 0.5, 1.0 - _Mark.y * 0.5)).rgb;
                return float4(IsMark(below), IsMark(above), 0.0, 1.0);
            }
            ENDCG
        }
    }

    Fallback Off
}
