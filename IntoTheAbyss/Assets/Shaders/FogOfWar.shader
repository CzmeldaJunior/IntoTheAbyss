// GDD 7.1: darkens every pixel that no player can see. Drawn once over the whole screen by FogOfWarFeature.
// FogOfWarManager fills in all _Fog values.
Shader "Hidden/IntoTheAbyss/FogOfWar"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "FogOfWar"

            ZTest Always
            ZWrite Off
            Cull Off

            // Multiplies the picture that is already there.
            Blend DstColor Zero, Zero One

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            // Must match MaxPlayers in FogOfWarManager.
            #define MAX_PLAYERS 2

            // One row per player: distance to the wall in each direction. The first ray points to +Z, then clockwise.
            Texture2D<float> _FogWallDistances;

            float4 _FogPlayerPositions[MAX_PLAYERS];
            float4 _FogPlayerForwards[MAX_PLAYERS]; // w half angle of the cone (radians)
            int _FogPlayerCount;
            int _FogRayCount;
            float4 _FogCone; // y edge softness (radians), z range, w range softness
            float4 _FogNear; // x range, y softness, z wall depth
            float4 _FogHiddenTint;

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

            // 1 in front of the wall, 0 behind it.
            float GetWallSight(float wallDistance, float distance)
            {
                float lit = wallDistance + _FogNear.z;
                return 1.0 - smoothstep(lit, lit + 0.15, distance);
            }

            // 0 = not seen, 1 = fully seen. The shape must match CanSee in PlayerVision.cs.
            float GetSight(int player, float3 positionWS)
            {
                float2 offset = positionWS.xz - _FogPlayerPositions[player].xz;
                float distance = max(length(offset), 0.001);
                float2 direction = offset / distance;

                float angle = acos(clamp(dot(direction, _FogPlayerForwards[player].xz), -1.0, 1.0));
                float halfAngle = _FogPlayerForwards[player].w;
                float cone = 1.0 - smoothstep(halfAngle - _FogCone.y, halfAngle, angle);
                cone *= 1.0 - smoothstep(_FogCone.z - _FogCone.w, _FogCone.z, distance);

                float nearCircle = 1.0 - smoothstep(_FogNear.x, _FogNear.x + _FogNear.y, distance);

                // Use the two closest rays, so the edges of shadows are smooth.
                float ray = frac(atan2(direction.x, direction.y) / TWO_PI) * _FogRayCount;
                int firstRay = (int)floor(ray) % _FogRayCount;
                int secondRay = (firstRay + 1) % _FogRayCount;
                float firstWall = _FogWallDistances.Load(int3(firstRay, player, 0));
                float secondWall = _FogWallDistances.Load(int3(secondRay, player, 0));
                float wall;

                if (abs(firstWall - secondWall) < 1.0)
                {
                    // Both rays hit the same wall: blend the distances, or the edge along the wall is jagged.
                    wall = GetWallSight(lerp(firstWall, secondWall, frac(ray)), distance);
                }
                else
                {
                    // The edge of a wall: blend the results.
                    wall = lerp(GetWallSight(firstWall, distance), GetWallSight(secondWall, distance), frac(ray));
                }

                // Not max(): where both are half faded it leaves a dark notch between the circle and the cone.
                float shape = 1.0 - (1.0 - cone) * (1.0 - nearCircle);

                return shape * wall;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.positionCS.xy / _ScaledScreenParams.xy;

                #if UNITY_REVERSED_Z
                    float depth = SampleSceneDepth(uv);
                #else
                    float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, SampleSceneDepth(uv));
                #endif

                float3 positionWS = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);

                float sight = 0.0;

                for (int i = 0; i < _FogPlayerCount; i++)
                {
                    sight = max(sight, GetSight(i, positionWS));
                }

                return half4(lerp(_FogHiddenTint.rgb, float3(1.0, 1.0, 1.0), sight), 1.0);
            }
            ENDHLSL
        }
    }
}
