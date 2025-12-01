Shader "Custom/URPPointGaussian"
{
    Properties
    {
        _PointSize ("Point Size", Float) = 0.02
        _Softness ("Softness", Float) = 0.5
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma target 4.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float size : TEXCOORD1;
            };

            StructuredBuffer<float3> _Positions;
            StructuredBuffer<float4> _Colors;

            float _PointSize;
            float _Softness;

            float3 _CameraPosWS;

            Varyings vert(uint id : SV_VertexID)
            {
                Varyings o;

                float3 worldPos = _Positions[id];
                float4 color = _Colors[id];

                // Compute billboard size (screen space)
                float dist = distance(worldPos, _CameraPosWS);
                float pixelSize = _PointSize / max(dist, 0.001);

                // Create quad  (4 vertices per point)
                uint quadID = id % 4;
                float2 offsets[4] = {
                    float2(-1, -1),
                    float2( 1, -1),
                    float2(-1,  1),
                    float2( 1,  1)
                };

                float2 offset = offsets[quadID] * pixelSize;

                float3 posWS = worldPos + offset.x * UNITY_MATRIX_V._m00_m01_m02 + offset.y * UNITY_MATRIX_V._m10_m11_m12;

                o.positionHCS = TransformWorldToHClip(posWS);
                o.color = color;
                o.uv = offset * 0.5 + 0.5;
                o.size = pixelSize;

                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv * 2 - 1;
                float r = dot(uv, uv);

                // Gaussian falloff
                float alpha = exp(-r * _Softness);

                return half4(i.color.rgb, alpha * i.color.a);
            }

            ENDHLSL
        }
    }
}
