Shader "WildIsle/Water"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.04, 0.22, 0.26, 0.92)
        _Shallow ("Shallow", Color) = (0.20, 0.72, 0.68, 0.62)
        _Foam ("Foam", Color) = (0.95, 0.93, 0.86, 1)
        _SunColor ("Sun", Color) = (1, 0.95, 0.8, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4 _Deep;
            float4 _Shallow;
            float4 _Foam;
            float4 _SunColor;
            float4 _WildSunDir;

            float Wave(float2 xz)
            {
                float t = _Time.y;
                return sin(xz.x * 0.33 + t * 1.35) * 0.09
                     + cos(xz.y * 0.41 + t * 1.05) * 0.07
                     + sin((xz.x + xz.y) * 0.18 + t * 0.65) * 0.05;
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 pos = TransformObjectToWorld(v.positionOS.xyz);
                float2 xz = pos.xz;
                pos.y += Wave(xz);
                float e = 0.35;
                float hL = Wave(xz + float2(-e, 0));
                float hR = Wave(xz + float2(e, 0));
                float hD = Wave(xz + float2(0, -e));
                float hU = Wave(xz + float2(0, e));
                float3 n = normalize(float3(hL - hR, e * 2.0, hD - hU));
                o.positionWS = pos;
                o.normalWS = n;
                o.positionCS = TransformWorldToHClip(pos);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 view = SafeNormalize(_WorldSpaceCameraPos - i.positionWS);
                float fres = pow(1.0 - saturate(dot(n, view)), 3.0);
                float3 sunDir = normalize(_WildSunDir.xyz);
                float spec = pow(saturate(dot(n, SafeNormalize(sunDir + view))), 180.0);
                float spark = pow(saturate(sin(i.positionWS.x * 1.7 + _Time.y * 2.2) * sin(i.positionWS.z * 1.3 - _Time.y * 1.6)), 8.0);
                float3 col = lerp(_Deep.rgb, _Shallow.rgb, saturate(fres * 1.15 + spark * 0.15));
                col += _Foam.rgb * fres * 0.28;
                col += _SunColor.rgb * spec * 0.85 * saturate(sunDir.y * 2.0 + 0.15);
                col = MixFog(col, i.fog);
                float alpha = lerp(0.78, 0.94, fres);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
