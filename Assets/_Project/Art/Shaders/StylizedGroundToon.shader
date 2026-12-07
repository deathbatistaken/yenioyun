Shader "GardenArcade/StylizedGroundToon"
{
    Properties
    {
        _GrassLight("Light Grass Color", Color) = (0.45, 0.82, 0.35, 1)
        _GrassDark("Dark Grass Color", Color) = (0.32, 0.65, 0.22, 1)
        _PatternScale("Pattern Scale", Float) = 0.25
        _ToonRampSmooth("Toon Smoothness", Range(0.01, 0.5)) = 0.08
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _GrassLight;
                half4 _GrassDark;
                float _PatternScale;
                float _ToonRampSmooth;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS);

                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.normalWS = normalInput.normalWS;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Düzenli ve stilize zemin ton geçişi (Checker / subtle grid tone)
                float check = sin(input.positionWS.x * _PatternScale) * cos(input.positionWS.z * _PatternScale);
                float blend = smoothstep(-0.2, 0.2, check);
                half3 baseColor = lerp(_GrassDark.rgb, _GrassLight.rgb, blend);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half NdotL = saturate(dot(input.normalWS, mainLight.direction));
                half toonLight = smoothstep(0.1 - _ToonRampSmooth, 0.1 + _ToonRampSmooth, NdotL) * mainLight.shadowAttenuation;

                half3 ambient = SampleSH(input.normalWS) * 0.5;
                half3 lightColor = mainLight.color * (toonLight * 0.60 + 0.40);

                half3 finalColor = baseColor * saturate(ambient + lightColor);
                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }
}
