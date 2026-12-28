// The heir's eyes over the 3D den, one full-screen pass: Colorblind greys
// the world, Nearsighted blurs the far (upper) part of the picture and
// Night-Blind darkens the edges. The interface is drawn after it, so cues
// stay sharp. It sits in Resources so WebGL builds always include it.
Shader "Hidden/GaliosDen/Perception"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _Desaturate ("Desaturate", Range(0, 1)) = 0
        _Blur ("Blur radius in pixels", Float) = 0
        _BlurFrom ("Blur starts at screen height", Range(0, 1)) = 0.45
        _Vignette ("Edge darkness", Range(0, 1)) = 0
        _Sides ("Width over the column's", Float) = 1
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
            float _Desaturate;
            float _Blur;
            float _BlurFrom;
            float _Vignette;
            float _Sides; // see GaliosDenSenses: a wide window is no cure

            fixed4 frag (v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                fixed4 c = tex2D(_MainTex, uv);

                if (_Blur > 0.001)
                {
                    float k = saturate((uv.y - _BlurFrom) / (1.0 - _BlurFrom + 1e-4));
                    float2 r = _MainTex_TexelSize.xy * _Blur * k;
                    fixed4 sum = c * 0.2;
                    sum += tex2D(_MainTex, uv + float2(r.x, 0)) * 0.1;
                    sum += tex2D(_MainTex, uv - float2(r.x, 0)) * 0.1;
                    sum += tex2D(_MainTex, uv + float2(0, r.y)) * 0.1;
                    sum += tex2D(_MainTex, uv - float2(0, r.y)) * 0.1;
                    sum += tex2D(_MainTex, uv + r * 0.7071) * 0.1;
                    sum += tex2D(_MainTex, uv - r * 0.7071) * 0.1;
                    sum += tex2D(_MainTex, uv + float2(r.x, -r.y) * 0.7071) * 0.1;
                    sum += tex2D(_MainTex, uv + float2(-r.x, r.y) * 0.7071) * 0.1;
                    c = sum;
                }

                float grey = dot(c.rgb, float3(0.3, 0.59, 0.11));
                c.rgb = lerp(c.rgb, grey.xxx, _Desaturate);

                float2 d = (uv - 0.5) * float2(1.15 * _Sides, 0.95);
                float edge = smoothstep(0.22, 0.72, length(d));
                c.rgb *= 1.0 - _Vignette * edge;
                return c;
            }
            ENDCG
        }
    }

    Fallback Off
}
