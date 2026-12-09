// Two-tone toon lighting for the low-poly cast and the dungeon.
// Hemisphere ambient comes from global colours set by the game, so nothing
// depends on baked lighting. _Flash whitens a character for a hit frame.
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
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            fixed4 _LightColor0;
            float4 _GD_AmbientTop;
            float4 _GD_AmbientBottom;
            float4 _GD_RimColor;
            float _GD_Unlit;
            float _UseVertexColor;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
                UNITY_DEFINE_INSTANCED_PROP(float, _Emission)
                UNITY_DEFINE_INSTANCED_PROP(float, _Flash)
                UNITY_DEFINE_INSTANCED_PROP(float4, _FlashColor)
                UNITY_DEFINE_INSTANCED_PROP(float, _RimStrength)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float4 color : COLOR;
                UNITY_FOG_COORDS(2)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 baseColor = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
                float emission = UNITY_ACCESS_INSTANCED_PROP(Props, _Emission);
                // Baked meshes carry colour in RGB and emission / 3 in alpha.
                baseColor.rgb = lerp(baseColor.rgb, baseColor.rgb * i.color.rgb, _UseVertexColor);
                emission = lerp(emission, i.color.a * 3.0, _UseVertexColor);
                float flash = UNITY_ACCESS_INSTANCED_PROP(Props, _Flash);
                float4 flashColor = UNITY_ACCESS_INSTANCED_PROP(Props, _FlashColor);
                float rimStrength = UNITY_ACCESS_INSTANCED_PROP(Props, _RimStrength);

                float3 n = normalize(i.worldNormal);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float3 v = normalize(_WorldSpaceCameraPos - i.worldPos);

                float ndl = dot(n, l);
                float band = smoothstep(-0.02, 0.08, ndl);
                float3 lit = lerp(0.42, 1.0, band) * _LightColor0.rgb;
                float3 ambient = lerp(_GD_AmbientBottom.rgb, _GD_AmbientTop.rgb, n.y * 0.5 + 0.5);
                float rim = pow(1.0 - saturate(dot(n, v)), 3.0) * rimStrength;

                float3 col = baseColor.rgb * (lit + ambient) + rim * _GD_RimColor.rgb;
                col += baseColor.rgb * emission;
                col = lerp(col, flashColor.rgb, flash);
                // ?gfx=unlit (a diagnostic): the plain colour, no lighting maths at all.
                col = lerp(col, baseColor.rgb, _GD_Unlit);

                fixed4 result = fixed4(col, 1);
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ForwardAdd" }
            Blend One One
            ZWrite Off
            // Pull the light pass a hair toward the camera. Phone GPUs (tile based)
            // do not always rasterise this pass to exactly the depth the base pass
            // wrote, so without the offset the torchlight dropped out in flickering
            // screen-aligned blocks.
            Offset -1, -1

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"

            fixed4 _LightColor0;
            float _GD_Unlit;
            float _UseVertexColor;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float4 color : COLOR;
                UNITY_FOG_COORDS(2)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 baseColor = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
                baseColor.rgb = lerp(baseColor.rgb, baseColor.rgb * i.color.rgb, _UseVertexColor);
                float3 n = normalize(i.worldNormal);
                float3 toLight = _WorldSpaceLightPos0.xyz - i.worldPos * _WorldSpaceLightPos0.w;
                float3 l = normalize(toLight);
                UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
                float band = smoothstep(0.0, 0.15, dot(n, l));
                fixed4 result = fixed4(baseColor.rgb * _LightColor0.rgb * band * atten * (1.0 - _GD_Unlit), 0);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, result, fixed4(0, 0, 0, 0));
                return result;
            }
            ENDCG
        }
    }

    Fallback Off
}
