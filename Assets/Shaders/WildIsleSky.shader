Shader "WildIsle/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.23, 0.48, 0.72, 1)
        _Horizon ("Horizon", Color) = (0.96, 0.78, 0.55, 1)
        _Bottom ("Bottom", Color) = (0.05, 0.14, 0.16, 1)
        _SunColor ("Sun", Color) = (1, 0.96, 0.85, 1)
        _Star ("Stars", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Pass
        {
            ZWrite Off
            Cull Off
            Fog { Mode Off }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Top;
            fixed4 _Horizon;
            fixed4 _Bottom;
            fixed4 _SunColor;
            float _Star;
            float4 _WildSunDir;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float h = saturate(dir.y * 0.5 + 0.5);
                float horizonBand = pow(1.0 - abs(dir.y), 8.0);
                fixed3 col = lerp(_Bottom.rgb, _Top.rgb, smoothstep(0.0, 0.65, dir.y * 0.5 + 0.5));
                col = lerp(col, _Horizon.rgb, horizonBand);
                float3 sunDir = normalize(_WildSunDir.xyz);
                float sun = pow(saturate(dot(dir, sunDir)), 1400.0);
                float halo = pow(saturate(dot(dir, sunDir)), 6.0);
                col += _SunColor.rgb * (sun * 2.4 + halo * 0.45);
                float2 cell = floor(dir.xz / max(0.08, abs(dir.y) + 0.25) * 42.0);
                float s = step(0.972, Hash(cell));
                float tw = 0.65 + 0.35 * sin(_Time.y * 2.3 + Hash(cell + 3.0) * 20.0);
                col += s * tw * _Star * saturate(dir.y) * fixed3(0.85, 0.9, 1.0);
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
    FallBack Off
}
