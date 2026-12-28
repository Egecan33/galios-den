// Particles and glows without a texture: a soft disc computed from the UVs,
// tinted by vertex colour (the particle system's colour over lifetime).
// Additive with _Falloff = 1 for sparks and light, alpha-blended without it for
// smoke, dust and shadows.
Shader "GaliosDen/SoftGlow"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Softness ("Softness", Range(0.01, 1)) = 0.6
        [Toggle] _Falloff ("Fall off like light", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Softness;
            float _Falloff;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                UNITY_FOG_COORDS(1)
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float d = length(i.uv - 0.5) * 2.0;
                float a = 1.0 - smoothstep(1.0 - _Softness, 1.0, d);
                // Light thins out from its middle and has no edge; dust and shadows are discs with a soft one.
                float s = d * d;
                a = lerp(a, exp(-s * 2.3) * saturate(1.0 - s * s), _Falloff);
                fixed4 col = i.color;
                col.a *= a;
                UNITY_APPLY_FOG_COLOR(i.fogCoord, col, fixed4(0, 0, 0, 0));
                return col;
            }
            ENDCG
        }
    }

    Fallback Off
}
