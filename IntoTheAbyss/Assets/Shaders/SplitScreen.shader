// GDD 2.7: puts player 2's view on their side of the dividing line and draws the line.
// Drawn once over player 1's picture by SplitScreenFeature. SplitScreenCamera fills in all _Split values.
Shader "Hidden/IntoTheAbyss/SplitScreen"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "SplitScreen"

            ZTest Always
            ZWrite Off
            Cull Off

            // Player 1's side is left as it is.
            Blend SrcAlpha OneMinusSrcAlpha, Zero One

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            Texture2D<float4> _SplitSecondView;

            float4 _SplitLine; // xy direction on the screen from player 1 to player 2, z half of the line's width in pixels
            float4 _SplitColor1;
            float4 _SplitColor2;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings Vert(uint vertexID : SV_VertexID)
            {
                Varyings output;
                output.positionCS = GetFullScreenTriangleVertexPosition(vertexID);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // The second view always has the full size, this picture can be smaller (render scale under 1).
                float2 fullSize;
                _SplitSecondView.GetDimensions(fullSize.x, fullSize.y);
                float2 uv = input.positionCS.xy / _ScaledScreenParams.xy;

                // Pixels from the line: negative on player 1's side, positive on player 2's.
                float side = dot((uv - 0.5) * fullSize, _SplitLine.xy);

                float isSecond = saturate(side + 0.5);
                float isLine = saturate(_SplitLine.z - abs(side) + 0.5) * saturate(_SplitLine.z);

                float3 view = _SplitSecondView.SampleLevel(sampler_LinearClamp, uv, 0).rgb;
                float3 lineColor = lerp(_SplitColor1.rgb, _SplitColor2.rgb, isSecond);

                // The line lies over both views, the second view only over its own side.
                float alpha = isLine + isSecond * (1.0 - isLine);
                float3 color = (lineColor * isLine + view * isSecond * (1.0 - isLine)) / max(alpha, 0.0001);

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
