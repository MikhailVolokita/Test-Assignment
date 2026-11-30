Shader "Hidden/SdrMapping_UniversalRP"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend Off

        Pass
        {
            PackageRequirements
            {
                "com.unity.render-pipelines.universal"
            }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #include "interop_urp.hlsl"
            #include "../Shaders/fullscreen.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D_X(_MainTex);
            float2 _TISdrMapping; // x: URP TonemappingMode, y: exposure multiplier

            FullScreenVertexOutput Vert(FullScreenVertexInput input)
            {
                FullScreenVertexOutput output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                GetFullScreenVertexData(input, output.vertex, output.uv);
                return output;
            }

            half4 Frag(FullScreenVertexOutput input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4  color  = LOAD_TEXTURE2D_X(_MainTex, uint2(input.vertex.xy));
                float3 mapped = max(0, (float3)color.rgb * _TISdrMapping.y);
                if (_TISdrMapping.x == 2)
                    mapped = AcesTonemap(unity_to_ACES(mapped));
                else if (_TISdrMapping.x == 1)
                    mapped = NeutralTonemap(mapped);
                color.rgb = saturate(mapped);
                return color;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
