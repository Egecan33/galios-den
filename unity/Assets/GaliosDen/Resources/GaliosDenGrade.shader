// The last pass over the 3D picture on High (see SceneGrade): bright things
// bloom, the place gets its grade and dark corners, and a heavy blow or a
// scene's focus may blur it for a moment. All of it in one draw; only the
// bloom works on small copies first.
Shader "GaliosDen/Grade"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "black" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_ST;
    float4 _Step;

    // Four soft taps: a copy half the size without shimmer.
    float3 Four(float2 uv)
    {
        float2 s = _Step.xy;
        return (tex2D(_MainTex, uv + s * float2(-1, -1)).rgb + tex2D(_MainTex, uv + s * float2(1, -1)).rgb
            + tex2D(_MainTex, uv + s * float2(-1, 1)).rgb + tex2D(_MainTex, uv + s * float2(1, 1)).rgb) * 0.25;
    }
    ENDCG

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        // 0: only what is brighter than any lit surface can be (the toon shader holds those under 0.92).
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            float3 Bright(float2 uv)
            {
                float3 c = tex2D(_MainTex, uv).rgb;
                float peak = max(c.r, max(c.g, c.b));
                float over = saturate((peak - 0.9) / 0.1);
                // White armour, paper and a face beside the fire are pale, a flame is coloured: only strong colour feeds the glow in full.
                float low = min(c.r, min(c.g, c.b));
                float hue = smoothstep(0.35, 0.68, (peak - low) / max(peak, 0.001));
                return c * (over * over * lerp(0.1, 1.0, hue));
            }

            fixed4 frag (v2f_img i) : SV_Target
            {
                float2 s = _Step.xy;
                float3 c = (Bright(i.uv + s * float2(-1, -1)) + Bright(i.uv + s * float2(1, -1))
                    + Bright(i.uv + s * float2(-1, 1)) + Bright(i.uv + s * float2(1, 1))) * 0.25;
                return fixed4(c, 1);
            }
            ENDCG
        }

        // 1: half the size
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            fixed4 frag (v2f_img i) : SV_Target { return fixed4(Four(i.uv), 1); }
            ENDCG
        }

        // 2: twice the size, laid over the sharper copy
        Pass
        {
            Blend One One

            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            fixed4 frag (v2f_img i) : SV_Target
            {
                float2 s = _Step.xy;
                float3 c = Four(i.uv) * 0.5 + tex2D(_MainTex, i.uv).rgb * 0.14
                    + (tex2D(_MainTex, i.uv + float2(s.x * 1.6, 0)).rgb + tex2D(_MainTex, i.uv - float2(s.x * 1.6, 0)).rgb
                    + tex2D(_MainTex, i.uv + float2(0, s.y * 1.6)).rgb + tex2D(_MainTex, i.uv - float2(0, s.y * 1.6)).rgb) * 0.09;
                return fixed4(c * 0.72, 1);
            }
            ENDCG
        }

        // 3: a soft picture, one way at a time
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            fixed4 frag (v2f_img i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb * 0.227;
                c += (tex2D(_MainTex, i.uv + _Step.xy * 1.385).rgb + tex2D(_MainTex, i.uv - _Step.xy * 1.385).rgb) * 0.316;
                c += (tex2D(_MainTex, i.uv + _Step.xy * 3.231).rgb + tex2D(_MainTex, i.uv - _Step.xy * 3.231).rgb) * 0.0703;
                return fixed4(c, 1);
            }
            ENDCG
        }

        // 4: the finished picture
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            sampler2D _BloomTex;
            sampler2D _SoftTex;
            float4 _MainTex_TexelSize;
            float4 _Darks;
            float4 _Lights;
            float4 _Shape; // saturation, contrast, bloom, vignette
            float4 _Smear; // xy along the blow, z outwards, w width / height
            float4 _Focus; // xy where, z radius in picture heights, w how much
            float4 _FocusShape; // xy the middle of an outward smear

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 small : TEXCOORD1;
            };

            v2f vert (appdata_img v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.small = v.texcoord;
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0) o.small.y = 1 - o.small.y;
                #endif
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 col = tex2D(_MainTex, i.uv).rgb;
                float2 along = _Smear.xy + (i.small - _FocusShape.xy) * _Smear.z;
                if (dot(along, along) > 0.0000004)
                {
                    float3 sum = col;
                    for (int k = 1; k <= 5; k++)
                    {
                        float2 off = along * (k * 0.1);
                        sum += tex2Dlod(_MainTex, float4(i.uv + off, 0, 0)).rgb + tex2Dlod(_MainTex, float4(i.uv - off, 0, 0)).rgb;
                    }

                    col = sum / 11.0;
                }

                if (_Focus.w > 0.0)
                {
                    float2 d = (i.small - _Focus.xy) * float2(_Smear.w, 1.0);
                    // Wider than tall figures are not: the focus is a standing oval.
                    float away = length(d * float2(1.25, 0.85)) / max(_Focus.z, 0.01);
                    col = lerp(col, tex2D(_SoftTex, i.small).rgb, smoothstep(0.75, 1.7, away) * _Focus.w);
                }

                // Laid over like light, so nothing burns out.
                float3 bloom = saturate(tex2D(_BloomTex, i.small).rgb * _Shape.z);
                // It lights what stands around a bright thing, not the thing: a red flask that glows stays red.
                col = saturate(col);
                float full = max(col.r, max(col.g, col.b));
                col = 1.0 - (1.0 - col) * (1.0 - bloom * (1.0 - 0.8 * full * full));

                float luma = dot(col, float3(0.3, 0.55, 0.15));
                col *= lerp(1.0, _Darks.rgb * 2.0, (1.0 - luma) * (1.0 - luma) * _Darks.a);
                col *= lerp(1.0, _Lights.rgb * 2.0, luma * _Lights.a);
                col = lerp(dot(col, float3(0.3, 0.55, 0.15)).xxx, col, _Shape.x);
                col = (col - 0.4) * _Shape.y + 0.4;

                float2 q = (i.small - 0.5) * 2.0;
                col *= 1.0 - _Shape.w * smoothstep(0.35, 1.9, dot(q, q));
                float speckle = frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715)))) - 0.5;
                return fixed4(saturate(col + speckle / 255.0), 1);
            }
            ENDCG
        }
    }

    Fallback Off
}
