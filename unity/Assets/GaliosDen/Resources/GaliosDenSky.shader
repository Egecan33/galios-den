// The sky over the Hall and the clouds in it: plain vertex colour, drawn first
// and never fogged (the haze is painted into it), with a breath of noise so a
// long dusk gradient does not fall into bands.
Shader "GaliosDen/Sky"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
            };

            v2f vert (float4 vertex : POSITION, float4 color : COLOR)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.color = color * _Color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.pos.xy;
                float speckle = frac(52.9829189 * frac(dot(p, float2(0.06711056, 0.00583715)))) - 0.5;
                return fixed4(i.color.rgb + speckle / 255.0, i.color.a);
            }
            ENDCG
        }
    }

    Fallback Off
}
