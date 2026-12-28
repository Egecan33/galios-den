// The skin of still water. It covers what lies under it (or the image of the
// place, see GaliosDenMirror) more the steeper you look down, and carries what a
// mirror image cannot: slow swell, and the lamps drawn out into broken streaks.
// Vertex colour: the water's own colour, alpha how much of it covers what is
// below when seen from straight above; a puddle's runs out to nothing at its rim.
Shader "GaliosDen/Water"
{
    Properties
    {
        _Glint ("Lamp streaks", Range(0, 4)) = 1.6
        _Swell ("Swell", Range(0, 1)) = 0.35
    }

    SubShader
    {
        // Over the image, under every glow.
        Tags { "Queue" = "Transparent-20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "../Shaders/GdWorld.cginc"

            sampler2D _GD_Grain;
            float _Glint;
            float _Swell;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float4 color : COLOR;
                UNITY_FOG_COORDS(1)
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 eye = _WorldSpaceCameraPos - i.worldPos;
                float depth = length(eye);
                float3 v = eye / max(depth, 0.001);
                float time = _Time.y * _GD_Water.y;
                // Two slow swells crossing; the finer one carries the lamps' streaks.
                float a = tex2D(_GD_Grain, i.worldPos.xz * float2(0.11, 0.07) + float2(time * 0.006, time * 0.011)).g - 0.5;
                float b = tex2D(_GD_Grain, i.worldPos.xz * float2(0.31, 0.13) - float2(time * 0.012, time * 0.007)).g - 0.5;
                float calm = 1.0 / (1.0 + depth * 0.05);
                float3 n = normalize(float3((a + b) * 0.16 * calm, 1.0, (a - b * 1.4) * 0.5 * calm));

                // Seen along the surface water is a mirror, seen from above it is itself.
                float look = 1.0 - saturate(v.y);
                float mirror = look * look;
                float cover = i.color.a * lerp(1.0, 0.3, mirror);
                // What it does not mirror from the place itself it takes from the haze above it.
                float3 col = lerp(i.color.rgb, unity_FogColor.rgb, mirror * 0.35);
                // The swell shows as faint light lines where it tips towards the haze.
                float line_ = smoothstep(0.1, 0.32, a + b * 0.6);
                col += unity_FogColor.rgb * line_ * _Swell * (0.25 + mirror);

                // Lamps: a tall narrow reflection, broken up by the swell.
                float3 r = reflect(-v, n);
                float3 streak = 0.0;
                int count = (int)min(_GD_LampCount, 8.0);
                for (int k = 0; k < count; k++)
                {
                    float3 to = _GD_LampPos[k].xyz - i.worldPos;
                    float square = max(dot(to, to), 0.01);
                    float3 l = to * rsqrt(square);
                    float2 side = normalize(float2(v.z, -v.x) + 0.0001);
                    float off = dot(r.xz - l.xz, side);
                    float up = r.y - l.y;
                    float fall = saturate(1.0 - square * _GD_LampPos[k].w * 0.35);
                    streak += _GD_LampColor[k].rgb * fall * exp(-off * off * 260.0 - up * up * 7.0);
                }

                streak *= _Glint * smoothstep(-0.22, 0.2, b + a * 0.5);
                float shine = saturate(max(streak.r, max(streak.g, streak.b)));
                fixed4 result = fixed4(lerp(col, streak / max(shine, 0.001), shine), saturate(cover + shine * 0.8 * saturate(i.color.a * 5.0)));
                UNITY_APPLY_FOG_COLOR(i.fogCoord, result, fixed4(GdHaze(GdHazeShare(i.worldPos)), 1));
                return result;
            }
            ENDCG
        }
    }

    Fallback Off
}
