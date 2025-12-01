Shader "Custom/PointCloudShader"
{
    Properties
    {
        _PointSize ("Point Size", Float) = 0.05
        _Attenuation ("Size Attenuation", Float) = 1.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 5.0

            #include "UnityCG.cginc"

            struct appdata
            {
                uint vertexID : SV_VertexID;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 col : COLOR;
                float size : PSIZE;
            };

            // Buffers
            StructuredBuffer<float3> _PointBuffer;
            StructuredBuffer<float4> _ColorBuffer;

            float _PointSize;
            float _Attenuation;
            float4x4 _LocalToWorld;

            v2f vert (appdata v)
            {
                v2f o;

                // Get point position from buffer
                float3 worldPos = mul(_LocalToWorld, float4(_PointBuffer[v.vertexID], 1.0)).xyz;
                o.pos = UnityObjectToClipPos(float4(worldPos, 1.0));

                // Get color from buffer
                o.col = _ColorBuffer[v.vertexID];

                // Calculate point size with distance attenuation
                float dist = distance(_WorldSpaceCameraPos, worldPos);
                o.size = _PointSize * _Attenuation / dist;

                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return i.col;
            }
            ENDCG
        }
    }

    Fallback "Diffuse"
}
