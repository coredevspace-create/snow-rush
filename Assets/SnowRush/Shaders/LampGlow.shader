// Halo d'une lampe de projecteur : carré toujours tourné vers la caméra (calculé dans le shader), halo doux calculé
// (sans texture). Il grandit avec la distance pour qu'une lampe lointaine reste un point lumineux : les rangées de
// projecteurs se voient de loin, même sans bloom (niveau BASSE). Couleur globale _FloodColor (noir le jour).
Shader "SnowRush/Lamp Glow"
{
    Properties
    {
        _Size ("Taille près de la caméra (m)", Float) = 1.4
        _MinAngle ("Taille minimale (part de la distance)", Float) = 0.01
        _Intensity ("Intensité", Range(0, 8)) = 1.2
        _TowardCamera ("Avancé vers la caméra (m)", Float) = 0.8
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+30" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "LampGlow"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Size;
                float _MinAngle;
                float _Intensity;
                float _TowardCamera;
            CBUFFER_END

            float4 _FloodColor;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float fogFactor : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 centerVS = TransformWorldToView(TransformObjectToWorld(float3(0.0, 0.0, 0.0)));
                float size = max(_Size, -centerVS.z * _MinAngle);
                // Avancé vers la caméra (qui regarde vers -Z en repère vue) : le halo n'est pas coupé par le boîtier de la lampe.
                centerVS.z += min(_TowardCamera, max(-centerVS.z - 0.5, 0.0));
                float3 positionVS = centerVS + float3(input.positionOS.xy * size, 0.0);
                output.positionCS = TransformWViewToHClip(positionVS);
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float r = length(input.uv * 2.0 - 1.0);
                float core = saturate(1.0 - r);
                float glow = core * core * core + 0.35 * exp(-r * 6.0) * core;
                half3 color = _FloodColor.rgb * (_Intensity * glow);
                color = MixFogColor(color, half3(0, 0, 0), input.fogFactor);
                return half4(color, 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
