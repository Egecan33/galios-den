// What every surface of the den shares: the soft limit on light, the way a room
// falls off around the fight, the haze and the lamps. All of it comes from
// globals the game sets (WorldAtmosphere, WorldLamps); nothing is baked by Unity.
// Plain floats throughout: some GLES3 phone compilers reject half in comparisons.
#ifndef GD_WORLD_INCLUDED
#define GD_WORLD_INCLUDED

#include "UnityCG.cginc"

float _GD_Unlit;
// How a place falls off around the fight: x contact darkness at the floor,
// y darkness of the vault, z dark foreground, w dark picture corners. All 0 = off.
float4 _GD_Depth;
// The shade of a place: rgb is the colour its dark side leans to, a how far.
float4 _GD_Shade;
// The far light the haze glows around (a gate, a window, the dusk): xyz where, w how wide.
float4 _GD_Beacon;
float4 _GD_BeaconColor;
// Mist on the floor: rgb colour, a strength. x of _GD_MistShape: how fast it thins with height, y where it begins.
float4 _GD_Mist;
float4 _GD_MistShape;
// x grain, y worn edges, z flicker of baked lamplight, w how much of that lamplight burns.
float4 _GD_Surface;
// The lamps, nearest first: xyz and 1 / range squared; rgb.
float _GD_LampCount;
float4 _GD_LampPos[8];
float4 _GD_LampColor[8];
// Moonlight through a row of windows, see GdWindows: rgb its colour, a on or off.
float4 _GD_Moon;
// The way to the moon: how far it runs along z and up y for one metre towards the windows; z the windows' plane; w one bay.
float4 _GD_MoonWay;
// The windows: x the middle of the first bay, y half width, z sill, w where the arch springs.
float4 _GD_Panes;
// The water: x its height, y how much its image sways (0 with reduced motion), z how far off it still holds an image.
float4 _GD_Water;

// 1 for hero, enemy and boss parts, 0 for masonry and props.
float GdActor(float rimStrength) { return saturate((rimStrength - 0.2) * 10.0); }

float GdLuma(float3 c) { return dot(c, float3(0.3, 0.55, 0.15)); }

// Keeps the hue and rolls off above 0.62 towards about 0.92.
float3 GdSoftClip(float3 c)
{
    float peak = max(c.r, max(c.g, c.b));
    float over = max(peak - 0.62, 0.0);
    float held = min(peak, 0.62) + over / (1.0 + over * 2.6);
    return c * (held / max(peak, 0.001));
}

// The composition of a room, for masonry only: soft contact at the floor, dim vault, dark foreground. Worked out at the
// vertices, as are the mist and the share of haze: they change slowly, and a phone has far fewer vertices than pixels.
float GdRoom(float3 worldPos, float up, float depth)
{
    float wall = 1.0 - saturate((up - 0.5) * 4.0);
    float nearFloor = saturate(1.0 - abs(worldPos.y) * 1.15);
    float contact = 1.0 - _GD_Depth.x * wall * nearFloor * nearFloor;
    float vault = 1.0 - _GD_Depth.y * smoothstep(3.6, 7.2, worldPos.y) * step(worldPos.y, 40.0);
    float front = 1.0 - _GD_Depth.z * (1.0 - smoothstep(1.6, 6.5, depth));
    return contact * vault * front;
}

// And its dark corners, which belong to the screen.
float GdCorner(float2 screen)
{
    float2 q = screen * 2.0 - 1.0;
    return 1.0 - _GD_Depth.w * smoothstep(0.55, 1.75, dot(q, q));
}

// How much of the far light the air towards a point has taken on, 0 to 1: more where the line of sight passes it.
float GdHazeShare(float3 worldPos)
{
    float3 ray = worldPos - _WorldSpaceCameraPos;
    float reach = max(length(ray), 0.001);
    ray /= reach;
    float3 to = _GD_Beacon.xyz - _WorldSpaceCameraPos;
    float along = max(dot(to, ray), 0.0);
    float3 miss = to - ray * along;
    float near = 1.0 / (1.0 + dot(miss, miss) / max(_GD_Beacon.w * _GD_Beacon.w, 0.01));
    return saturate(near * near * _GD_BeaconColor.a);
}

// What the air looks like towards a point: the fog, warmer by that share.
float3 GdHaze(float share) { return lerp(unity_FogColor.rgb, _GD_BeaconColor.rgb, share); }

// Mist that lies on the floor and thickens with distance: x of the result is how much of it covers the point.
float GdMist(float3 worldPos, float depth)
{
    float low = exp(-max(worldPos.y, 0.0) * _GD_MistShape.x);
    float far = saturate((depth - _GD_MistShape.y) * 0.06);
    return _GD_Mist.a * low * far * (2.0 - far);
}

// Moonlight at a point: follow the light back to the wall and see whether it came through the glass. The edge of
// the beam is as soft as the way was long, and the bars between the panes throw their shadow.
float3 GdWindows(float3 worldPos, float3 n)
{
    if (_GD_Moon.a < 0.01) return 0.0;
    float reach = worldPos.x - _GD_MoonWay.z;
    float2 at = float2(worldPos.z, worldPos.y) + _GD_MoonWay.xy * reach;
    float soft = 0.05 + max(reach, 0.0) * 0.045;
    float across = abs(frac((at.x - _GD_Panes.x) / _GD_MoonWay.w + 0.5) - 0.5) * _GD_MoonWay.w;
    // The head of the window is a half circle.
    float over = max(at.y - _GD_Panes.w, 0.0);
    float half_ = sqrt(max(_GD_Panes.y * _GD_Panes.y - over * over, 0.0));
    float open = smoothstep(-soft, soft, half_ - across) * smoothstep(-soft, soft, at.y - _GD_Panes.z) * step(over, _GD_Panes.y);
    float bar = smoothstep(0.02, 0.05 + soft * 0.9, across);
    float rung = abs(frac((at.y - _GD_Panes.z) / 0.84 + 0.5) - 0.5) * 0.84;
    bar *= lerp(0.45, 1.0, smoothstep(0.02, 0.05 + soft * 0.9, rung));
    float3 way = normalize(float3(-1.0, _GD_MoonWay.y, _GD_MoonWay.x));
    float facing = saturate(dot(n, way) * 0.9 + 0.1);
    return _GD_Moon.rgb * (open * lerp(1.0, bar, 0.75) * facing * step(0.0, reach) / (1.0 + reach * reach * 0.03));
}

// Every lamp near the camera, added up at a vertex. The bake cuts stone finely wherever lamplight bends, so a straight
// line between two vertices is near enough; walking the list for every pixel cost more than everything else the surface
// does, and nobody could tell the pictures apart. Light wraps past the edge of a form, as from a big soft flame.
// way is where the light comes from, for the glint a polished surface throws back.
float3 GdLamps(float3 worldPos, float3 n, float wrap, out float3 way)
{
    float3 sum = 0.0;
    way = 0.0;
    int count = (int)min(_GD_LampCount, 8.0);
    for (int i = 0; i < count; i++)
    {
        float3 to = _GD_LampPos[i].xyz - worldPos;
        float square = dot(to, to);
        float fall = saturate(1.0 - square * _GD_LampPos[i].w);
        fall *= fall / (1.0 + square * 0.12);
        float3 l = to * rsqrt(max(square, 0.0001));
        float3 light = _GD_LampColor[i].rgb * (fall * saturate(dot(n, l) * (1.0 - wrap) + wrap));
        sum += light;
        way += l * (light.r + light.g + light.b);
    }

    return sum;
}

#endif
