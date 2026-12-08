// Lueur du rider la nuit, ajoutée par-dessus son matériau (deuxième matériau du même maillage, additif) :
//   - contour lumineux : bord de la silhouette (normale presque perpendiculaire au regard), pour détacher le rider
//     d'un fond sombre comme d'une neige éclairée ;
//   - bandes réfléchissantes : masque dans les UV du corps (Riders/rider_reflective_mask), plus vives quand elles font
//     face à la caméra, comme un catadioptre éclairé par les phares.
// Sert aussi aux sangles du sac à dos et à la vitre de la lampe frontale (masque blanc, sans contour).
// Rangé dans Resources : le matériau est créé en jeu (RiderLighting), le shader doit être inclus dans le build.
Shader "SnowRush/Rider Night Glow"
{
    Properties
    {
        [NoScaleOffset] _StripMask ("Bandes : masque (UV du corps)", 2D) = "black" {}
        [HDR] _StripColor ("Bandes : couleur", Color) = (0, 0, 0, 0)
        _StripFacing ("Bandes : plus vives de face (0 = partout pareil)", Range(0, 1)) = 0.6
        [HDR] _RimColor ("Contour : couleur", Color) = (0, 0, 0, 0)
        _RimPower ("Contour : finesse", Range(0.5, 8)) = 3
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "RiderNightGlow"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_StripMask);
            SAMPLER(sampler_StripMask);

            CBUFFER_START(UnityPerMaterial)
                float4 _StripColor;
                float _StripFacing;
                float4 _RimColor;
                float _RimPower;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // SafeNormalize : une normale nulle ne doit jamais donner de NaN (le bloom l'étalerait sur tout l'écran).
                float3 normalWS = SafeNormalize(input.normalWS);
                float3 viewWS = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
                float facing = saturate(dot(normalWS, viewWS));
                float rim = pow(max(1.0 - facing, 1e-4), _RimPower);
                half mask = SAMPLE_TEXTURE2D(_StripMask, sampler_StripMask, input.uv).r;
                half strip = mask * lerp(1.0, facing, _StripFacing);
                half3 color = _StripColor.rgb * strip + _RimColor.rgb * rim;
                color = MixFogColor(color, half3(0, 0, 0), input.fogFactor);
                return half4(max(color, 0), 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
