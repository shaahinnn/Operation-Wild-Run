
Shader "Wild Run/Mountain Bedrock"
{
    Properties
    {
        [MainTexture] _BaseMap("Bedrock", 2D) = "white" {}
        [MainColor] _BaseColor("Stone tint", Color) = (1,1,1,1)
        _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Float) = 1
        _Metallic("Metallic", Range(0,1)) = 0
        _Smoothness("Smoothness", Range(0,1)) = .18
        _Surface("Surface", Float) = 0
        _Cull("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "MountainForward"
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment MountainFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fog
            #define REQUIRES_WORLD_SPACE_POS_INTERPOLATOR
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            half4 MountainFragment(Varyings input) : SV_Target
            {
                float3 origin = TransformObjectToWorld(float3(0, 0, 0));
                float range = origin.z - GetCameraPositionWS().z;
                float coverage = 1.0 - smoothstep(240.0, 370.0, range);
                if (coverage < 1.0)
                {
                    float noise = InterleavedGradientNoise(floor(input.positionCS.xy), 0);
                    clip(coverage - noise - 0.0001);
                }

                half4 color;
                LitPassFragment(input, color);

                float3 rock = input.positionWS - origin;
                float ledges = sin(rock.y * .31 + rock.x * .055 + sin(rock.z * .125 + rock.x * .04) * 1.4);
                float weather = sin(rock.x * .19 + sin(rock.z * .13) * 2.1) * sin(rock.y * .18 + rock.z * .13);
                half3 stain = lerp(half3(.74,.79,.73), half3(1.11,1.05,1.00), saturate(.5 + .18 * ledges + .32 * weather));
                float rim = (1.0 - smoothstep(15.0, 37.0, abs(rock.x))) *
                    (1.0 - smoothstep(7.0, 35.0, min(abs(rock.z - 33.0), abs(rock.z - 234.0))));
                float detail = (1.0 - smoothstep(105.0, 255.0, range)) * (1.0 - rim);
                color.rgb *= lerp(half3(1,1,1), stain, detail);
                return color;
            }
            ENDHLSL
        }
    }
}
