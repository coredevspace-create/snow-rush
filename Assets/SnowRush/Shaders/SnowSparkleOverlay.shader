// Passe ajoutée PAR-DESSUS le matériau de neige habituel (URP Lit), en mode additif :
//   - scintillement de la neige (niveaux MOYENNE et HAUTE, interrupteur global _SnowRushSparkle) : chaque pixel de la
//     texture de micro-facettes porte une direction aléatoire ; il s'allume quand elle est alignée avec la
//     demi-direction soleil/caméra, comme les cristaux de neige au soleil. Les paillettes changent quand la caméra
//     bouge, disparaissent à l'ombre et s'estompent avec la distance ;
//   - la nuit, flaques de lumière des projecteurs de piste (composant Floodlights) : jusqu'à 16 projecteurs proches,
//     calculés par sommet (les flaques sont grandes et douces : le maillage de 2 m suffit), sans lumière temps réel.
//     Chaque projecteur a sa teinte (couleur × intensité × fondu) : celui qui entre ou sort de la sélection s'estompe.
// Ajoutée comme second matériau du terrain par le composant SnowSparkle.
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
        _FloodAlbedo ("Blancheur de la neige sous les projecteurs", Range(0, 1)) = 0.85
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
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #define FLOOD_MAX 16 // = Floodlights.MaxLights

            TEXTURE2D(_SparkleTex);
            SAMPLER(sampler_SparkleTex);

            CBUFFER_START(UnityPerMaterial)
                float _SparkleScale;
                float _SparkleIntensity;
                float _SparkleSharpness;
                float _NormalBias;
                float _FadeStart;
                float _FadeEnd;
                float _FloodAlbedo;
            CBUFFER_END

            // Réglés par le jeu pour toute la scène (SnowSparkle, Floodlights).
            float _SnowRushSparkle;            // 1 : paillettes (MOYENNE, HAUTE) ; 0 : projecteurs seuls (BASSE, la nuit)
            float4 _FloodLights[FLOOD_MAX];    // xyz = point d'où part la lumière (monde), w = portée (m)
            float4 _FloodTints[FLOOD_MAX];     // rgb = couleur × intensité × fondu (linéaire)
            float _FloodCount;                 // projecteurs utilisés (0 le jour)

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
                half4 floodFog : TEXCOORD2; // rgb = lumière des projecteurs, a = facteur de brouillard
            };

            // Projecteurs : lumière qui tombe d'en haut (cône large vers le bas), atténuée avec la distance.
            half3 FloodLighting(float3 positionWS, float3 normalWS)
            {
                half3 sum = 0;
                int count = (int)_FloodCount;
                [loop] for (int i = 0; i < FLOOD_MAX; i++)
                {
                    if (i >= count) break;
                    float4 l = _FloodLights[i];
                    float3 toLamp = l.xyz - positionWS;
                    float d2 = dot(toLamp, toLamp);
                    float r2 = l.w * l.w;
                    if (d2 >= r2) continue;
                    float3 L = toLamp * rsqrt(max(d2, 1e-4));
                    float atten = 1.0 - d2 / r2;
                    atten *= atten;
                    float spot = smoothstep(0.3, 0.8, L.y);
                    sum += _FloodTints[i].rgb * (atten * spot * saturate(dot(normalWS, L)));
                }
                return sum * _FloodAlbedo;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                half3 flood = 0;
                if (_FloodCount > 0.5) flood = FloodLighting(positions.positionWS, normalize(output.normalWS));
                output.floodFog = half4(flood, ComputeFogFactor(positions.positionCS.z));
                return output;
            }

            float Glint(float2 uv, float3 normalWS, float3 halfDir)
            {
                float3 facet = SAMPLE_TEXTURE2D_LOD(_SparkleTex, sampler_SparkleTex, uv, 0).rgb * 2.0 - 1.0;
                facet = normalize(facet + normalWS * _NormalBias);
                return pow(saturate(dot(facet, halfDir)), _SparkleSharpness);
            }

            half3 Sparkle(Varyings input, float3 cameraPos)
            {
                float distanceToCamera = distance(cameraPos, input.positionWS);
                float fade = 1.0 - saturate((distanceToCamera - _FadeStart) / max(_FadeEnd - _FadeStart, 0.01));
                if (fade <= 0.0) return 0;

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
                return glint * _SparkleIntensity * fade * lit * mainLight.color;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 color = input.floodFog.rgb;
                // Texture des facettes sans mipmaps : lecture au niveau 0, possible dans une branche.
                if (_SnowRushSparkle > 0.5) color += Sparkle(input, GetCameraPositionWS());
                // Passe additive : le brouillard l'éteint (fondu vers le noir), comme il cache la neige au loin.
                color = MixFogColor(color, half3(0, 0, 0), input.floodFog.a);
                return half4(color, 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
