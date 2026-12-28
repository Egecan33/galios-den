// The image of a place in still water: the same baked meshes, turned upside
// down under the surface and drawn as they are lit above it. A true mirror for
// the price of drawing the walls once more; no second camera, no texture.
Shader "GaliosDen/Mirror"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Emission ("Emission", Range(0, 3)) = 0
        _Flash ("Flash", Range(0, 1)) = 0
        _FlashColor ("Flash Color", Color) = (1, 1, 1, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.15
        [Toggle] _UseVertexColor ("Use Vertex Color (baked meshes)", Float) = 1
    }

    SubShader
    {
        // After the world itself, so the causeway in front has already hidden most of it.
        Tags { "RenderType" = "Mirror" "Queue" = "Geometry+20" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #define GD_MIRROR
            #include "../Shaders/GdToon.cginc"
            ENDCG
        }
    }

    Fallback Off
}
