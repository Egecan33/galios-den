// What the key light sees (KeyShadow, High only): depth and nothing else.
// The cast throws its shadow whole; of a corridor's masonry only what stands
// low in the lane does (_GD_Casters: half width, height, floor).
Shader "GaliosDen/Caster"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        Pass
        {
            ColorMask 0
            Cull Off
            Offset 1.2, 2

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float4 _GD_Casters;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float, _RimStrength)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float actor = step(0.3, UNITY_ACCESS_INSTANCED_PROP(Props, _RimStrength));
                float inside = step(abs(i.worldPos.x), _GD_Casters.x) * step(i.worldPos.y, _GD_Casters.y) * step(_GD_Casters.z, i.worldPos.y);
                clip(max(actor, inside) - 0.5);
                return 0;
            }
            ENDCG
        }
    }

    Fallback Off
}
