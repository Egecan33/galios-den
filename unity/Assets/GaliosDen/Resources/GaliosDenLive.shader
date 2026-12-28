// A live picture on the interface: a model, or the shrine, drawn by a camera onto nothing. What the camera left is
// premultiplied, so it is laid over the screen that way: edges stay clean, and a glow drawn over nothing adds its
// light to what lies behind the picture. It sits in Resources so WebGL builds always include it.
Shader "Hidden/GaliosDen/Live"
{
    Properties
    {
        [PerRendererData] _MainTex ("Picture", 2D) = "black" {}
        _Fade ("Soft border, share of the picture", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Fade;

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
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                c.a = saturate(c.a);
                c.rgb *= i.color.rgb;
                float2 border = saturate(min(i.uv, 1.0 - i.uv) / max(_Fade, 0.0001));
                border = border * border * (3.0 - 2.0 * border);
                return c * (i.color.a * border.x * border.y);
            }
            ENDCG
        }
    }

    Fallback Off
}
