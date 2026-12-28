// Finishes a photograph (CodexPhotos): the model was drawn two or three times too large on nothing; here it is
// filtered down into its cell of the atlas. Pass 0 keeps it cut out, with clean edges. Pass 1 sets an heir's face
// into its medallion: a wall in the class colour with a lamp on it, the heir's own soft shadow on that wall, and a
// round edge. It sits in Resources so WebGL builds always include it.
Shader "Hidden/GaliosDen/Photo"
{
    Properties
    {
        _MainTex ("Shot", 2D) = "black" {}
        _Back ("Wall colour", Color) = (0.2, 0.3, 0.55, 1)
        _Tap ("Tap offset in texels", Float) = 0.5
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    fixed4 _Back;
    float _Tap;

    // Premultiplied by coverage, as the cleared target left it.
    float4 Shot(float2 uv)
    {
        float2 d = _MainTex_TexelSize.xy * _Tap;
        return 0.25 * (tex2D(_MainTex, uv + d) + tex2D(_MainTex, uv - d)
            + tex2D(_MainTex, uv + float2(d.x, -d.y)) + tex2D(_MainTex, uv + float2(-d.x, d.y)));
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            float4 frag (v2f_img i) : SV_Target
            {
                float4 c = Shot(i.uv);
                // The colour just outside the edge is the edge's own, so the interface can filter the picture without a dark seam.
                float2 d = _MainTex_TexelSize.xy * _Tap * 4.0;
                float4 near = c * 8.0 + tex2D(_MainTex, i.uv + float2(d.x, 0)) + tex2D(_MainTex, i.uv - float2(d.x, 0))
                    + tex2D(_MainTex, i.uv + float2(0, d.y)) + tex2D(_MainTex, i.uv - float2(0, d.y));
                return float4(near.rgb / max(near.a, 0.0001), c.a);
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            float4 frag (v2f_img i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);
                float4 c = Shot(i.uv);

                // The wall: lit from the upper left, where the key light stands, and falling off to the lower right.
                float lamp = 1.0 - smoothstep(0.0, 1.55, length(p - float2(-0.3, 0.42)));
                float3 wall = _Back.rgb * (0.42 + 1.05 * lamp) + float3(0.10, 0.075, 0.05) * lamp * lamp;

                // The heir's shadow on it, soft, down and to the right.
                float2 o = float2(-0.055, 0.045);
                float shade = tex2D(_MainTex, i.uv + o).a * 0.36 + tex2D(_MainTex, i.uv + o * 1.7).a * 0.2
                    + tex2D(_MainTex, i.uv + o * float2(1.5, 0.4)).a * 0.22 + tex2D(_MainTex, i.uv + o * float2(0.4, 1.5)).a * 0.22;
                wall *= 1.0 - 0.42 * shade;

                float3 col = wall * (1.0 - c.a) + c.rgb;
                // The frame's own shade along the rim.
                col *= 1.0 - 0.45 * smoothstep(0.72, 1.0, r);
                float edge = fwidth(r) * 1.2;
                return float4(col, 1.0 - smoothstep(0.985 - edge, 0.985, r));
            }
            ENDCG
        }
    }
}
