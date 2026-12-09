// One-pass edge smoothing (the small FXAA of Timothy Lottes) for the 3D picture, used only when the
// scene was drawn without real multisampling. Edges along the local luma gradient get a short blur
// along the edge, flat areas pass through unchanged.
Shader "Hidden/GaliosDen/Fxaa"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            #define REDUCE_MIN (1.0 / 128.0)
            #define REDUCE_MUL (1.0 / 8.0)
            #define SPAN_MAX 8.0

            float Luma(float3 c) { return dot(c, float3(0.299, 0.587, 0.114)); }

            float4 frag (v2f_img i) : SV_Target
            {
                float2 t = _MainTex_TexelSize.xy;
                float2 uv = i.uv;
                float3 nw = tex2D(_MainTex, uv + float2(-1.0, -1.0) * t).rgb;
                float3 ne = tex2D(_MainTex, uv + float2(1.0, -1.0) * t).rgb;
                float3 sw = tex2D(_MainTex, uv + float2(-1.0, 1.0) * t).rgb;
                float3 se = tex2D(_MainTex, uv + float2(1.0, 1.0) * t).rgb;
                float4 m = tex2D(_MainTex, uv);
                float lNW = Luma(nw), lNE = Luma(ne), lSW = Luma(sw), lSE = Luma(se), lM = Luma(m.rgb);
                float lMin = min(lM, min(min(lNW, lNE), min(lSW, lSE)));
                float lMax = max(lM, max(max(lNW, lNE), max(lSW, lSE)));

                float2 dir;
                dir.x = -((lNW + lNE) - (lSW + lSE));
                dir.y = ((lNW + lSW) - (lNE + lSE));
                float reduce = max((lNW + lNE + lSW + lSE) * (0.25 * REDUCE_MUL), REDUCE_MIN);
                float rcpMin = 1.0 / (min(abs(dir.x), abs(dir.y)) + reduce);
                dir = clamp(dir * rcpMin, -SPAN_MAX, SPAN_MAX) * t;

                float3 a = 0.5 * (tex2D(_MainTex, uv + dir * (1.0 / 3.0 - 0.5)).rgb + tex2D(_MainTex, uv + dir * (2.0 / 3.0 - 0.5)).rgb);
                float3 b = a * 0.5 + 0.25 * (tex2D(_MainTex, uv + dir * -0.5).rgb + tex2D(_MainTex, uv + dir * 0.5).rgb);
                float lB = Luma(b);
                return float4((lB < lMin || lB > lMax) ? a : b, m.a);
            }
            ENDCG
        }
    }

    Fallback Off
}
