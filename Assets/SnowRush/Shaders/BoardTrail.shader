// Trace de planche dans la neige : ruban posé sur la piste qui ASSOMBRIT la neige en dessous
// (multiplication, donc juste à l'ombre comme au soleil) avec un creux bleuté au centre et deux bourrelets
// légèrement plus clairs sur les bords. Le ruban est construit par le composant BoardTrails.
// Données par sommet : uv.x = position en travers (0..1), couleur.a = intensité (fondu aux extrémités).
Shader "SnowRush/Board Trail"
{
    Properties
    {
        _GrooveColor ("Couleur du creux", Color) = (0.72, 0.79, 0.9, 1)
        _GrooveDepth ("Force du creux", Range(0, 1)) = 0.6
        _GrooveWidth ("Largeur du creux", Range(0.05, 0.6)) = 0.26
        _Rim ("Bourrelets clairs", Range(0, 0.5)) = 0.1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-80" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "BoardTrail"
            Tags { "LightMode" = "UniversalForward" }
            // Résultat = 2 x source x destination : 0,5 laisse la neige intacte, moins l'assombrit, plus l'éclaircit.
            Blend DstColor SrcColor
            ZWrite Off
            ZTest LEqual
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _GrooveColor;
                half _GrooveDepth;
                half _GrooveWidth;
                half _Rim;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float fogFactor : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.uv = input.uv;
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float x = input.uv.x - 0.5;
                float strength = input.color.a;
                float groove = exp(-(x * x) / max(_GrooveWidth * _GrooveWidth, 1e-4));
                float rimDistance = (abs(x) - 0.4) / 0.07;
                float rim = exp(-rimDistance * rimDistance);

                float3 factor = lerp(float3(1.0, 1.0, 1.0), _GrooveColor.rgb, saturate(groove * _GrooveDepth * strength));
                factor *= 1.0 + _Rim * rim * strength;
                // Dans le brouillard, la trace s'efface (facteur ramené vers 1).
                factor = MixFogColor(factor, float3(1.0, 1.0, 1.0), input.fogFactor);
                return half4(factor * 0.5, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
