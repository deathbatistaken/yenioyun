Shader "GardenArcade/StylizedWater"
{
    Properties
    {
        _ShallowColor("Shallow Water", Color) = (0.35, 0.85, 0.95, 0.85)
        _DeepColor("Deep Water", Color) = (0.10, 0.45, 0.80, 0.95)
        _WaveSpeed("Wave Speed", Float) = 1.8
        _FoamEdge("Foam Sharpness", Range(0.1, 1.0)) = 0.4
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        LOD 200
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                float _WaveSpeed;
                float _FoamEdge;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 pos = input.positionOS.xyz;

                // Hafif su yüzeyi dalgalanması
                float wave = sin(_Time.y * _WaveSpeed + pos.x * 4.0 + pos.z * 4.0) * 0.02;
                pos.y += wave;

                VertexPositionInputs vertexInput = GetVertexPositionInputs(pos);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS);

                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.normalWS = normalInput.normalWS;
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float ripple = sin(_Time.y * (_WaveSpeed * 1.5) + input.uv.x * 12.0) * cos(_Time.y * (_WaveSpeed * 1.2) + input.uv.y * 12.0);
                float rippleFactor = smoothstep(0.1, 0.1 + _FoamEdge, ripple);

                half4 waterCol = lerp(_DeepColor, _ShallowColor, rippleFactor * 0.4 + 0.3);

                // Köpük parıltısı
                float foam = step(0.85, ripple);
                half3 finalColor = lerp(waterCol.rgb, half3(1, 1, 1), foam * 0.5);

                return half4(finalColor, waterCol.a);
            }
            ENDHLSL
        }
    }
}
