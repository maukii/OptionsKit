// The PS1 look for the demo: vertices snap to a coarse grid, textures warp across big polygons, lighting per vertex and fog
Shader "Options Kit Demo/PSX"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Snap ("Snap Grid", Vector) = (160, 120, 0, 0)
        _Light ("Light Direction", Vector) = (0.4, 0.8, -0.3, 0)
        _Ambient ("Ambient", Color) = (0.35, 0.32, 0.5, 1)
        _FogColor ("Fog Color", Color) = (0.16, 0.12, 0.26, 1)
        _Fog ("Fog Start End", Vector) = (8, 26, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "AlphaTest" }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float4 _Snap;
            float4 _Light;
            fixed4 _Ambient;
            fixed4 _FogColor;
            float4 _Fog;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                // uv times w, divided again per pixel, which undoes the perspective correction
                float3 uv : TEXCOORD0;
                fixed4 light : COLOR0;
                float fog : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float4 clip = UnityObjectToClipPos(v.vertex);
                float2 grid = _Snap.xy;
                clip.xy = round(clip.xy / clip.w * grid) / grid * clip.w;
                o.pos = clip;
                o.uv = float3(TRANSFORM_TEX(v.uv, _MainTex) * clip.w, clip.w);
                float3 normal = UnityObjectToWorldNormal(v.normal);
                float diffuse = saturate(dot(normal, normalize(_Light.xyz)));
                o.light = fixed4(_Ambient.rgb + diffuse * (1 - _Ambient.rgb), 1) * _Color;
                float depth = -UnityObjectToViewPos(v.vertex).z;
                o.fog = saturate((depth - _Fog.x) / (_Fog.y - _Fog.x));
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv.xy / i.uv.z) * i.light;
                clip(c.a - 0.5);
                c.rgb = lerp(c.rgb, _FogColor.rgb, i.fog);
                return c;
            }
            ENDCG
        }
    }
}
