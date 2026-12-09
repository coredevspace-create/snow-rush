// Image plate, sans éclairage ni brouillard, pour la vitrine des menus (ShowcaseBackdrop) :
//   - fond illustré derrière le rider : plaque loin derrière lui, opaque mais dessinée avec les objets transparents
//     (file 2501, juste après le ciel et les objets opaques) : le test de profondeur la cache derrière le rider, et ni
//     le ciel ni une profondeur préparée à l'avance (depth priming) ne peuvent la recouvrir ou l'écarter ;
//   - ombre de contact sous la planche : transparente (_SrcBlend = SrcAlpha, _DstBlend = OneMinusSrcAlpha), sans
//     écriture de profondeur (_ZWrite = 0), cachée par la planche.
// Rangé dans Resources : les matériaux sont créés en jeu, le shader doit être inclus dans le build.
Shader "SnowRush/Showcase Backdrop"
{
    Properties
    {
        [MainTexture] _MainTex ("Image", 2D) = "white" {}
        [MainColor] _Color ("Teinte", Color) = (1, 1, 1, 1)
        [Enum(Off, 0, On, 1)] _ZWrite ("Écriture de la profondeur", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Mélange : source", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Mélange : destination", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+1" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ShowcaseBackdrop"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * _Color;
            }
            ENDHLSL
        }
    }
}
