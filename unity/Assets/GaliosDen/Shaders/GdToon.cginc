// The toon surface: one vertex and one fragment stage, shared by the world and
// its image in the water (GD_MIRROR). See Toon.shader for what it draws.
#ifndef GD_TOON_INCLUDED
#define GD_TOON_INCLUDED

#include "GdWorld.cginc"

fixed4 _LightColor0;
float4 _GD_AmbientTop;
float4 _GD_AmbientBottom;
float4 _GD_RimColor;
float _UseVertexColor;
sampler2D _GD_Grain;

UNITY_INSTANCING_BUFFER_START(Props)
    UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
    UNITY_DEFINE_INSTANCED_PROP(float, _Emission)
    UNITY_DEFINE_INSTANCED_PROP(float, _Flash)
    UNITY_DEFINE_INSTANCED_PROP(float4, _FlashColor)
    UNITY_DEFINE_INSTANCED_PROP(float, _RimStrength)
UNITY_INSTANCING_BUFFER_END(Props)

#ifdef GD_HIGH
// The key light's own picture of the fight (KeyShadow, High only).
UNITY_DECLARE_SHADOWMAP(_GD_KeyMap);
float4x4 _GD_KeyMatrix;
// x one texel, y how far apart the looks are, z how dark a shadow gets, w how far off the surface to look from.
float4 _GD_KeyShape;

// How much of the key reaches a point, 0 to 1: sixteen looks, each already smoothed by the card, so the edge is soft.
// Most of a picture is all light or all shadow: the four outermost looks agree there, and the other twelve are saved.
float GdKeyShadow(float3 worldPos, float3 n)
{
    float3 at = mul(_GD_KeyMatrix, float4(worldPos + n * _GD_KeyShape.w, 1.0)).xyz;
    float2 q = abs(at.xy - 0.5) * 2.0;
    float inside = (1.0 - smoothstep(0.8, 0.98, max(q.x, q.y))) * _GD_KeyShape.z;
    if (inside <= 0.0) return 1.0;
    float apart = _GD_KeyShape.x * _GD_KeyShape.y;
    float2 far = float2(1.5, -1.5) * apart;
    float corners = UNITY_SAMPLE_SHADOW(_GD_KeyMap, float3(at.xy + far.xx, at.z)) + UNITY_SAMPLE_SHADOW(_GD_KeyMap, float3(at.xy + far.xy, at.z))
        + UNITY_SAMPLE_SHADOW(_GD_KeyMap, float3(at.xy + far.yx, at.z)) + UNITY_SAMPLE_SHADOW(_GD_KeyMap, float3(at.xy + far.yy, at.z));
    float2 agree = step(float2(corners, 3.999), float2(0.001, corners));
    if (agree.x + agree.y > 0.5) return 1.0 - (1.0 - corners * 0.25) * inside;

    float sum = corners;
    [unroll] for (int y = 0; y < 4; y++)
    {
        [unroll] for (int x = 0; x < 4; x++)
        {
            bool corner = (x == 0 || x == 3) && (y == 0 || y == 3);
            if (!corner) sum += UNITY_SAMPLE_SHADOW(_GD_KeyMap, float3(at.xy + (float2(x, y) - 1.5) * apart, at.z));
        }
    }

    return 1.0 - (1.0 - sum / 16.0) * inside;
}
#endif

struct appdata
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float4 color : COLOR;
    float4 edges : TEXCOORD0;
    float3 lamplight : TEXCOORD1;
    float4 material : TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct v2f
{
    float4 pos : SV_POSITION;
    float3 worldNormal : TEXCOORD0;
    float4 worldPos : TEXCOORD1;  // w = metal gloss
    float4 color : COLOR;
    UNITY_FOG_COORDS(2)
    float4 edges : TEXCOORD3;
    float4 lamplight : TEXCOORD4; // rgb baked lamplight as it burns now, w shade
    float4 grain : TEXCOORD5;     // xy where on the noise tile, z material, w seed
    float3 live : TEXCOORD6;      // the live lamps' light
    float3 liveWay : TEXCOORD7;   // and where it comes from
    float3 air : TEXCOORD8;       // x the room's own dark, y mist, z how much of the far light the haze took on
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
    #ifdef GD_MIRROR
    // Drawn upside down under the water, lit as it stands above it. The image sways a little, more the deeper it hangs.
    float3 image = o.worldPos.xyz;
    float below = max(_GD_Water.x - image.y, 0.0);
    image.x += sin(image.y * 5.0 + image.z * 0.7 + _Time.y * 1.4) * min(below, 3.0) * 0.012 * _GD_Water.y;
    o.pos = mul(UNITY_MATRIX_VP, float4(image, 1.0));
    o.worldPos.y = _GD_Water.x * 2.0 - o.worldPos.y;
    o.worldNormal.y = -o.worldNormal.y;
    #endif
    float away = distance(o.worldPos.xyz, _WorldSpaceCameraPos);
    o.air = float3(GdRoom(o.worldPos.xyz, o.worldNormal.y, away), GdMist(o.worldPos.xyz, away), GdHazeShare(o.worldPos.xyz));
    o.color = v.color;
    o.edges = v.edges;
    float kind = v.material.z * 10.2;
    float actor = GdActor(UNITY_ACCESS_INSTANCED_PROP(Props, _RimStrength));
    float flicker = 1.0 + _GD_Surface.z * sin(_Time.y * 6.3 + o.worldPos.z * 1.7 + sin(_Time.y * 3.1 + o.worldPos.x));
    float burning = step(0.5, floor(kind + 0.5)) * (1.0 - actor) * flicker * _GD_Surface.w;
    o.lamplight = float4(v.lamplight * (2.0 * burning), v.material.y);
    o.live = GdLamps(o.worldPos.xyz, normalize(o.worldNormal), lerp(0.3, 0.12, actor), o.liveWay);
    // The tile lies on the side of the block this face looks to, in the block's own metres,
    // two to a tile (a corridor segment is four, so the pattern runs on into the next).
    float3 side = abs(v.normal);
    float2 at = side.y > side.x && side.y > side.z ? v.vertex.xz : (side.x > side.z ? v.vertex.zy : v.vertex.xy);
    o.grain = float4(at * 0.5 + floor(v.material.w * 8.0) * 0.125, kind, v.material.w);
    UNITY_TRANSFER_FOG(o, o.pos);
    return o;
}

fixed4 frag (v2f i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    #ifdef GD_MIRROR
    // Only what stands above the water has an image in it.
    clip(i.worldPos.y - _GD_Water.x);
    #endif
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
    float3 l = _WorldSpaceLightPos0.xyz; // a direction, already one long
    float3 eye = _WorldSpaceCameraPos - i.worldPos.xyz;
    float depth = length(eye);
    float3 v = eye / max(depth, 0.001);
    float3 r = reflect(-v, n);

    // ---------- The surface: only what went through the bake has a material. ----------
    float kind = floor(i.grain.z + 0.5);
    float solid = step(0.5, kind) * (1.0 - actor);
    float wood = step(1.5, kind) * step(kind, 2.5);
    float metal = step(2.5, kind) * step(kind, 3.5);
    float cloth = step(3.5, kind) * step(kind, 4.5);
    float bone = step(4.5, kind);
    float stone = 1.0 - saturate(wood + metal + cloth + bone);
    float4 fine = tex2D(_GD_Grain, i.grain.xy) - 0.5;
    float4 wide = tex2D(_GD_Grain, i.grain.yx * 0.27 + i.grain.w) - 0.5;
    float mottle = fine.r * (stone * 0.11 + bone * 0.08 + cloth * 0.12 + metal * 0.06)
        + wide.g * (stone * 0.15 + wood * 0.2 + bone * 0.16 + metal * 0.16 + cloth * 0.07)
        + fine.b * (wood * 0.5 + metal * 0.06);
    baseColor.rgb *= 1.0 + mottle * _GD_Surface.x * solid;

    // Worn edges: the rim of each stone is a little paler, broken up by the grain. A rim thinner than
    // a pixel fades instead of crawling.
    float2 span = i.edges.xy + i.edges.zw;
    float rimWidth = clamp(min(span.x, span.y) * 0.07, 0.003, 0.02);
    float edge = min(min(i.edges.x, i.edges.y), min(i.edges.z, i.edges.w));
    float pixel = max(depth * 0.0012, 0.0001);
    float worn = 1.0 - smoothstep(rimWidth * 0.3, rimWidth + pixel, edge + (fine.r * 0.7 + wide.g * 2.6) * rimWidth);
    worn *= saturate(rimWidth / (pixel * 1.6)) * solid * (1.0 - cloth) * _GD_Surface.y;
    // Inside the rim the face swells: a touch darker towards its edges, so no block is one flat tone.
    float swell = smoothstep(0.0, 0.42, edge / max(min(span.x, span.y), 0.02) * 1.6);
    baseColor.rgb *= 1.0 - (1.0 - swell) * 0.14 * solid * (1.0 - cloth) * _GD_Surface.y;

    // ---------- The key. Shade, mid, light: a face turned to it is a step brighter than one it only grazes. ----------
    float shadeIn = i.lamplight.w * solid;
    float ndl = dot(n, l);
    float band = smoothstep(-0.04, 0.12, ndl);
    float high = smoothstep(0.36, 0.72, ndl);
    float key = 1.0;
    #ifdef GD_HIGH
    // What looks away from the key is dark already.
    if (ndl > -0.04) key = GdKeyShadow(i.worldPos.xyz, n);
    band *= key;
    high *= key;
    #endif
    // The cast gets the flatter, fuller key: skin and cloth stay clear from the front.
    float3 lit = lerp(0.2 + 0.44 * band + 0.42 * high, 0.42 + 0.46 * band + 0.14 * high, actor) * _LightColor0.rgb;
    float3 ambient = lerp(_GD_AmbientBottom.rgb, _GD_AmbientTop.rgb, n.y * 0.5 + 0.5);
    // The cast is lifted a touch out of a dark room, so an enemy never sinks into it.
    ambient += actor * float3(0.09, 0.08, 0.1);
    float3 light = lit * (1.0 - shadeIn * 0.6) + ambient * (1.0 - shadeIn * 0.5);

    // The shade side leans to the place's own dark; actors keep more of their colour.
    float luma = GdLuma(baseColor.rgb);
    float shade = (1.0 - band) * lerp(0.4, 0.18, actor);
    shade = max(shade, shadeIn * 0.55);
    float3 dark = lerp(luma * float3(0.86, 0.9, 1.22), baseColor.rgb * _GD_Shade.rgb * 2.0, _GD_Shade.a);
    float3 albedo = lerp(baseColor.rgb, dark, shade);
    float3 col = albedo * light;
    col += albedo * light * worn * (0.3 + 0.7 * band) * lerp(0.42, 0.9, metal);

    // ---------- Metal: a dark horizon under a bright band of sky and one crisp highlight, so steel and gold read apart from cloth. ----------
    float gloss = max(i.worldPos.w, metal * solid * 0.8);
    float sky = smoothstep(-0.25, 0.1, r.y);
    float glintKey = smoothstep(0.90, 0.94, dot(n, normalize(l + v))) * key;
    col *= lerp(1.0, lerp(0.76, 1.1, sky), gloss);
    col += (baseColor.rgb * 0.4 + 0.16) * (glintKey * gloss);
    // Cloth has no highlight but a soft bloom of light where it turns away; bone lets a little light through.
    float turn = 1.0 - saturate(dot(n, v));
    col += baseColor.rgb * light * (cloth * solid * turn * turn * 0.5);
    col += baseColor.rgb * float3(0.1, 0.05, 0.04) * bone * solid * (1.0 - band);

    float rim = turn * turn * turn * rimStrength;
    rim *= lerp(0.12, 0.8 + 0.7 * saturate(n.y + 0.35), actor);
    col += rim * _GD_RimColor.rgb;
    float place = lerp(i.air.x * GdCorner(i.pos.xy / _ScreenParams.xy), 1.0, actor);
    col = GdSoftClip(col) * place;

    // ---------- Lamps: the live ones near the camera and the light the bake left on the stone. ----------
    float3 lamps = i.live;
    float shine = saturate(dot(r, i.liveWay) * rsqrt(max(dot(i.liveWay, i.liveWay), 0.0001)));
    shine *= shine; shine *= shine; shine *= shine; shine *= shine;
    float3 glint = lamps * shine;
    lamps *= 1.0 - shadeIn * 0.45;
    lamps += i.lamplight.rgb;
    // Beside a lamp the light levels off, so a table under a flame keeps its colour.
    float strong = max(lamps.r, max(lamps.g, lamps.b));
    float3 hue = lamps / max(strong, 0.001);
    lamps *= 1.5 / (1.0 + 0.55 * strong);
    // A flask that glows and a gold coin are known by their colour: what shines by itself takes little
    // lamplight, and strong paint is never mixed towards grey or towards the flame.
    float own = saturate(emission);
    lamps *= 1.0 - own * 0.7;
    float most = max(baseColor.r, max(baseColor.g, baseColor.b));
    float paint = smoothstep(0.45, 0.75, (most - min(baseColor.r, min(baseColor.g, baseColor.b))) / max(most, 0.001));
    float plain = (1.0 - own) * (1.0 - paint);
    // Where a flame is the main light the stone takes its colour: violet under a lantern is amber, not pink.
    float warm = smoothstep(0.35, 1.2, strong) * 0.5 * (1.0 - actor * 0.75) * plain;
    col *= lerp(1.0, 0.4 + 0.6 * hue, warm);
    // Warm light on violet stone goes pink; letting part of it see only the stone's
    // brightness keeps a flame's light the colour of the flame.
    float3 warmed = lerp(baseColor.rgb, luma.xxx, 0.3 * plain + warm * 0.5) * (1.0 + worn * 0.6);
    lamps = warmed * lamps + (baseColor.rgb * 0.5 + 0.12) * glint * gloss;
    // Moonlight through the windows falls on whatever stands in it, stone or cast.
    lamps += lerp(baseColor.rgb * 0.8 + 0.18, baseColor.rgb * 0.65, actor) * GdWindows(i.worldPos.xyz, n) * (1.0 - shadeIn * 0.6);
    // Screen, not add: lamplight fills the darks and can never burn a lit face to white.
    lamps = saturate(lamps * lerp(place, 1.0, 0.35) * (1.0 - _GD_Unlit));
    col = 1.0 - (1.0 - saturate(col)) * (1.0 - lamps);
    // Each channel fills up on its own, which turns lit gold to lemon. Strong paint is given its hue back.
    float lamplit = saturate(max(lamps.r, max(lamps.g, lamps.b)) * 1.5);
    col = lerp(col, baseColor.rgb * (max(col.r, max(col.g, col.b)) / max(most, 0.001)), paint * lamplit * 0.65);

    // The rooms are painted a little fuller than the light alone would leave them.
    col = max(lerp(GdLuma(col).xxx, col, 1.0 + 0.15 * (1.0 - actor) * (1.0 - _GD_Unlit)), 0.0);

    col += baseColor.rgb * emission;
    col = lerp(col, flashColor.rgb, flash);
    // ?gfx=unlit (a diagnostic): the plain colour, no lighting maths at all.
    col = lerp(col, baseColor.rgb, _GD_Unlit);

    #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
    float mist = i.air.y * (1.0 - actor * 0.6) * (1.0 - saturate(emission));
    col = lerp(col, _GD_Mist.rgb, saturate(mist) * (1.0 - _GD_Unlit));
    #endif
    fixed4 result = fixed4(col, 1);
    #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
    // Fire burns through the haze that hides the wall beside it.
    i.fogCoord.x = lerp(i.fogCoord.x, 1.0, saturate(emission * 0.8) * 0.65);
    #endif
    UNITY_APPLY_FOG_COLOR(i.fogCoord, result, fixed4(GdHaze(i.air.z), 1));
    #ifdef GD_MIRROR
    // Far down the corridor the water holds only the haze; beyond its reach nothing is drawn at all (DungeonView).
    result.rgb = lerp(unity_FogColor.rgb, result.rgb, saturate((_GD_Water.z + _WorldSpaceCameraPos.z - i.worldPos.z) * 0.125));
    #endif
    return result;
}

#endif
