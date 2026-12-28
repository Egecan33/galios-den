// Toon lighting in three steps (shade, mid, light) for the low-poly cast and
// the dungeon. Hemisphere ambient, rim and the depth of a place come from
// globals the game sets (WorldAtmosphere), so nothing depends on baked light.
//
// One place tells masonry and actors apart: _RimStrength above 0.3 is an actor
// (hero, enemy, boss). Actors keep a clean light rim and full colour; masonry
// has almost no rim, a cooler, greyer shade side, soft contact darkness where
// walls and props meet the floor, a dim vault and a dark foreground, so the
// fight plane is the brightest calm thing in the picture.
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

    CGINCLUDE
    #include "UnityCG.cginc"

    float _GD_Unlit;
    // How a place falls off around the fight: x contact darkness at the floor,
    // y darkness of the vault, z dark foreground, w dark picture corners. All 0 = off.
    float4 _GD_Depth;

    // 1 for hero, enemy and boss parts, 0 for masonry and props.
    float GdActor(float rimStrength) { return saturate((rimStrength - 0.2) * 10.0); }

    // Keeps the hue and rolls off above 0.62 towards about 0.92.
    float3 GdSoftClip(float3 c)
    {
        float peak = max(c.r, max(c.g, c.b));
        float over = max(peak - 0.62, 0.0);
        float held = min(peak, 0.62) + over / (1.0 + over * 2.6);
        return c * (held / max(peak, 0.001));
    }

    // The composition of a room, for masonry only: soft contact at the floor, dim vault, dark foreground and corners.
    float GdPlace(float3 worldPos, float up, float2 screen, float actor)
    {
        float wall = 1.0 - saturate((up - 0.5) * 4.0);
        float nearFloor = saturate(1.0 - abs(worldPos.y) * 1.15);
        float contact = 1.0 - _GD_Depth.x * wall * nearFloor * nearFloor;
        float vault = 1.0 - _GD_Depth.y * smoothstep(3.6, 7.2, worldPos.y) * step(worldPos.y, 40.0);
        float depth = distance(worldPos, _WorldSpaceCameraPos);
        float front = 1.0 - _GD_Depth.z * (1.0 - smoothstep(1.6, 6.5, depth));
        float2 q = screen * 2.0 - 1.0;
        float corner = 1.0 - _GD_Depth.w * smoothstep(0.55, 1.75, dot(q, q));
        return lerp(contact * vault * front * corner, 1.0, actor);
    }
    ENDCG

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

            fixed4 _LightColor0;
            float4 _GD_AmbientTop;
            float4 _GD_AmbientBottom;
            float4 _GD_RimColor;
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
                float2 material : TEXCOORD3; // x = metal gloss, written by heroes and gear only
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float4 worldPos : TEXCOORD1; // w = metal gloss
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
                o.worldPos = float4(mul(unity_ObjectToWorld, v.vertex).xyz, v.material.x);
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
                float actor = GdActor(rimStrength);

                float3 n = normalize(i.worldNormal);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float3 v = normalize(_WorldSpaceCameraPos - i.worldPos.xyz);

                // Shade, mid, light: a face turned to the key is a step brighter than one it only grazes.
                float ndl = dot(n, l);
                float band = smoothstep(-0.04, 0.12, ndl);
                float high = smoothstep(0.42, 0.78, ndl);
                // The cast gets the flatter, fuller key: skin and cloth stay clear from the front.
                float3 lit = lerp(0.3 + 0.42 * band + 0.28 * high, 0.42 + 0.46 * band + 0.14 * high, actor) * _LightColor0.rgb;
                float3 ambient = lerp(_GD_AmbientBottom.rgb, _GD_AmbientTop.rgb, n.y * 0.5 + 0.5);
                // The cast is lifted a touch out of a dark room, so an enemy never sinks into it.
                ambient += actor * float3(0.09, 0.08, 0.1);

                // The shade side leans cool and a little grey; actors keep more of their colour.
                float luma = dot(baseColor.rgb, float3(0.3, 0.55, 0.15));
                float shade = (1.0 - band) * lerp(0.4, 0.18, actor);
                float3 albedo = lerp(baseColor.rgb, luma * float3(0.86, 0.9, 1.22), shade);

                float3 col = albedo * (lit + ambient);

                // Metal: a dark horizon under a bright sky band and one crisp highlight, so steel and gold read apart from cloth.
                float gloss = i.worldPos.w;
                float sky = smoothstep(-0.25, 0.1, reflect(-v, n).y);
                float glint = smoothstep(0.90, 0.94, dot(n, normalize(l + v)));
                col *= lerp(1.0, lerp(0.76, 1.1, sky), gloss);
                col += (baseColor.rgb * 0.4 + 0.16) * (glint * gloss);

                float rim = pow(1.0 - saturate(dot(n, v)), 3.0) * rimStrength;
                rim *= lerp(0.12, 0.8 + 0.7 * saturate(n.y + 0.35), actor);
                col += rim * _GD_RimColor.rgb;
                col = GdSoftClip(col) * GdPlace(i.worldPos.xyz, n.y, i.pos.xy / _ScreenParams.xy, actor);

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
            // Screen, not add: lamp light fills the darks and can never burn a lit face to white.
            Blend OneMinusDstColor One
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
            #include "AutoLight.cginc"

            fixed4 _LightColor0;
            float _UseVertexColor;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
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
                baseColor.rgb = lerp(baseColor.rgb, baseColor.rgb * i.color.rgb, _UseVertexColor);
                float actor = GdActor(UNITY_ACCESS_INSTANCED_PROP(Props, _RimStrength));
                float3 n = normalize(i.worldNormal);
                float3 toLight = _WorldSpaceLightPos0.xyz - i.worldPos * _WorldSpaceLightPos0.w;
                float3 l = normalize(toLight);
                UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
                float ndl = dot(n, l);
                float band = smoothstep(0.0, 0.3, ndl) * (0.55 + 0.45 * saturate(ndl));
                // Warm light on violet stone goes pink; letting half of it see only the stone's
                // brightness keeps a flame's pool the colour of the flame.
                float luma = dot(baseColor.rgb, float3(0.3, 0.5, 0.2));
                float3 albedo = lerp(baseColor.rgb, luma.xxx, lerp(0.6, 0.3, actor));
                float place = GdPlace(i.worldPos, n.y, i.pos.xy / _ScreenParams.xy, actor);
                fixed4 result = fixed4(albedo * _LightColor0.rgb * band * atten * place * (1.0 - _GD_Unlit), 0);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, result, fixed4(0, 0, 0, 0));
                return result;
            }
            ENDCG
        }
    }

    Fallback Off
}
