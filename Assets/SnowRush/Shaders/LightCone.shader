// Faisceau d'un projecteur de piste : cône additif, plus dense au centre (vu de face) qu'aux bords, qui s'efface vers
// le sol, près de la caméra, au loin et dans le brouillard. Couleur globale (_FloodColor, réglée par le composant
// Floodlights : noire le jour). Dessiné seulement la nuit, sur les mâts proches, aux niveaux MOYENNE et HAUTE.
// L'effacement au loin (_FarFade) cache le moment où un mât quitte la sélection des projecteurs proches.
Shader "SnowRush/Light Cone"
{
    Properties
    {
        _Intensity ("Intensité", Range(0, 2)) = 0.22
        _EdgePower ("Bords adoucis", Range(0.5, 8)) = 2.5
        _NearFade ("Fondu près de la caméra (m)", Float) = 14
        _FarFade ("Effacé au-delà de (m)", Float) = 200
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "LightCone"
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
                float _Intensity;
                float _EdgePower;
                float _NearFade;
                float _FarFade;
            CBUFFER_END

            float4 _FloodColor;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR; // a = 1 à la lampe, 0 au sol
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 alongFog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.alongFog = float2(input.color.a, ComputeFogFactor(positions.positionCS.z));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 toCamera = GetCameraPositionWS() - input.positionWS;
                float dist = length(toCamera);
                float facing = abs(dot(normalize(input.normalWS), toCamera / max(dist, 1e-4)));
                float edge = pow(facing, _EdgePower);
                float along = input.alongFog.x * input.alongFog.x;
                float nearFade = saturate(dist / max(_NearFade, 0.01));
                float farFade = saturate((_FarFade - dist) / max(_FarFade * 0.35, 0.01));
                half3 color = _FloodColor.rgb * (_Intensity * edge * along * nearFade * nearFade * farFade);
                color = MixFogColor(color, half3(0, 0, 0), input.alongFog.y);
                return half4(color, 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
