// Scintillement de la neige, dessiné PAR-DESSUS le matériau de neige habituel (URP Lit) en mode additif.
// Chaque pixel de la texture de micro-facettes porte une direction aléatoire : il s'allume quand elle est
// alignée avec la demi-direction soleil/caméra, comme les cristaux de neige au soleil. Les paillettes
// changent quand la caméra bouge, disparaissent à l'ombre et s'estompent avec la distance.
// Ajouté comme second matériau du terrain par le composant SnowSparkle (niveaux MOYENNE et HAUTE).
Shader "SnowRush/Snow Sparkle Overlay"
{
    Properties
    {
        [NoScaleOffset] _SparkleTex ("Micro-facettes (RGB = direction)", 2D) = "gray" {}
        _SparkleScale ("Répétitions du motif par mètre", Float) = 0.45
        _SparkleIntensity ("Intensité", Range(0, 20)) = 5
        _SparkleSharpness ("Finesse (plus haut = paillettes plus rares)", Range(50, 4000)) = 1400
        _NormalBias ("Orientation des facettes vers le haut", Range(0, 2)) = 0.7
        _FadeStart ("Début du fondu (m)", Float) = 8
        _FadeEnd ("Fin du fondu (m)", Float) = 36
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-70" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "SnowSparkle"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_SparkleTex);
            SAMPLER(sampler_SparkleTex);

            CBUFFER_START(UnityPerMaterial)
                float _SparkleScale;
                float _SparkleIntensity;
                float _SparkleSharpness;
                float _NormalBias;
                float _FadeStart;
                float _FadeEnd;
            CBUFFER_END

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

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            float Glint(float2 uv, float3 normalWS, float3 halfDir)
            {
                float3 facet = SAMPLE_TEXTURE2D(_SparkleTex, sampler_SparkleTex, uv).rgb * 2.0 - 1.0;
                facet = normalize(facet + normalWS * _NormalBias);
                return pow(saturate(dot(facet, halfDir)), _SparkleSharpness);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 cameraPos = GetCameraPositionWS();
                float distanceToCamera = distance(cameraPos, input.positionWS);
                float fade = 1.0 - saturate((distanceToCamera - _FadeStart) / max(_FadeEnd - _FadeStart, 0.01));
                if (fade <= 0.0) return half4(0, 0, 0, 0);

                float3 normalWS = normalize(input.normalWS);
                float3 viewDir = normalize(cameraPos - input.positionWS);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float3 halfDir = normalize(mainLight.direction + viewDir);

                // Coordonnées du motif recentrées près de la caméra (piste Sans fin : x = 7 km, z jusqu'à 20 km et plus) :
                // de grandes coordonnées de texture perdent en précision sur les GPU mobiles. L'origine avance par pas
                // de 64 motifs, et la seconde couche a 111 motifs pour 64 (1,734375) : le décalage tombe toujours sur
                // un nombre entier de motifs dans les deux couches, aucun saut visible.
                float period = 64.0 / max(_SparkleScale, 1e-4);
                float2 origin = floor(cameraPos.xz / period) * period;
                // Deux couches à des échelles différentes : pas de motif répétitif visible.
                float2 uv = (input.positionWS.xz - origin) * _SparkleScale;
                float glint = max(Glint(uv, normalWS, halfDir), Glint(uv * 1.734375 + float2(0.37, 0.61), normalWS, halfDir));

                float lit = saturate(dot(normalWS, mainLight.direction)) * mainLight.shadowAttenuation;
                float3 color = glint * _SparkleIntensity * fade * lit * mainLight.color;
                return half4(color, 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
