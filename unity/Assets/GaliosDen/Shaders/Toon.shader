// Toon lighting in three steps (shade, mid, light) for the low-poly cast and
// the dungeon. Hemisphere ambient, rim and the depth of a place come from
// globals the game sets (WorldAtmosphere), so nothing depends on baked light.
//
// One place tells masonry and actors apart: _RimStrength above 0.3 is an actor
// (hero, enemy, boss). Actors keep a clean light rim and full colour; masonry
// has almost no rim, a cooler shade side, soft contact darkness where walls
// and props meet the floor, a dim vault and a dark foreground, so the fight
// plane is the brightest calm thing in the picture.
//
// Everything is one pass: the key, the lamps (GdLamps) and the lamplight the
// bake left on the stone. What a mesh knows about its surface:
//   COLOR      paint, and emission / 3 in alpha (baked meshes)
//   TEXCOORD0  masonry: distance in metres to the four edges of the face
//   TEXCOORD1  masonry: baked lamplight at half its value
//   TEXCOORD3  x metal gloss (heroes, gear, enemies), y shade, z material (WorldSurface), w seed
// Unity gives zero for what a mesh leaves out, and zero is "none" for each of them.
//
// The sum of the lights is soft-clipped: colours keep their hue and stop at
// about 0.92. Only emission (flames, eyes) may burn to white.
// _Flash whitens a character for a hit frame.
Shader "GaliosDen/Toon"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Emission ("Emission", Range(0, 3)) = 0
        _Flash ("Flash", Range(0, 1)) = 0
        _FlashColor ("Flash Color", Color) = (1, 1, 1, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.35
        [Toggle] _UseVertexColor ("Use Vertex Color (baked meshes)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile _ GD_HIGH
            #include "GdToon.cginc"
            ENDCG
        }
    }

    Fallback Off
}
