// The elite's gold silhouette. One shader, two materials on each outline
// hull: the mask (queue Geometry+1) marks the elite's own pixels in the
// stencil without drawing; the line (Geometry+2) pushes the hull's far side
// out along smoothed normals in screen space and draws flat gold wherever
// the mask is not, so only the outer contour shows, at the same width at any
// distance. Unlit and fog-free: scene lights never change it. It sits in
// Resources so WebGL builds always include it.
Shader "Hidden/GaliosDen/EliteOutline"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.749, 0.208, 1)
        _Width ("Width (NDC units of the viewport height)", Float) = 0.0111
        _Pull ("Depth pull towards the camera (metres)", Float) = 0
        _Cull ("Cull", Float) = 1
        _ZTest ("ZTest", Float) = 4
        _ZWrite ("ZWrite", Float) = 1
        _ColorMask ("Color mask", Float) = 15
        _StencilComp ("Stencil comparison", Float) = 6
        _StencilPass ("Stencil pass", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+2" "IgnoreProjector" = "True" }

        Pass
        {
            Cull [_Cull]
            ZTest [_ZTest]
            ZWrite [_ZWrite]
            ColorMask [_ColorMask]

            Stencil
            {
                Ref 64
                ReadMask 64
                WriteMask 64
                Comp [_StencilComp]
                Pass [_StencilPass]
            }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Width;
            float _Pull;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
            };

            v2f vert (appdata v)
            {
                v2f o;
                float3 viewPos = UnityObjectToViewPos(v.vertex.xyz);
                float4 clip = mul(UNITY_MATRIX_P, float4(viewPos, 1));
                // Only the depth comes forward, so the line still wraps feet planted on the floor
                // without the contour growing on screen.
                float4 pulled = mul(UNITY_MATRIX_P, float4(viewPos.xy, viewPos.z + _Pull, 1));
                clip.z = pulled.z / pulled.w * clip.w;
                // The smoothed normal, turned to the screen; measured in pixels so the width is the same both ways.
                float3 viewNormal = mul((float3x3)UNITY_MATRIX_IT_MV, v.normal);
                float2 projected = float2(viewNormal.x * UNITY_MATRIX_P[0][0], viewNormal.y * UNITY_MATRIX_P[1][1]);
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 pixels = projected * float2(aspect, 1);
                float len = length(pixels);
                float2 dir = len > 1e-5 ? pixels / len : float2(0, 0);
                clip.xy += dir * float2(1 / aspect, 1) * _Width * clip.w;
                o.pos = clip;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return _Color;
            }
            ENDCG
        }
    }

    Fallback Off
}
