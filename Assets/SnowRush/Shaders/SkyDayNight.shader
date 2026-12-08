// Ciel du jeu : l'HDRI du jour (même projection et même rotation que Skybox/Panoramic), un crépuscule et une nuit
// étoilée calculés, mélangés selon _Night (0 = jour, 0,5 = crépuscule, 1 = nuit), que règle le composant DayNightCycle.
// La nuit : dégradé bleu nuit (l'horizon prend la couleur du brouillard), étoiles qui scintillent, lune avec halo.
// Sans HDRI (_HasTexture = 0), le jour est un simple dégradé.
Shader "SnowRush/Sky Day Night"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("HDRI du jour (latitude/longitude)", 2D) = "grey" {}
        [ToggleUI] _HasTexture ("Utiliser l'HDRI", Float) = 1
        _Tint ("Teinte du jour", Color) = (0.5, 0.5, 0.5, 0.5)
        [Gamma] _Exposure ("Exposition du jour", Range(0, 8)) = 1.0
        _Rotation ("Rotation de l'HDRI", Range(0, 360)) = 0
        _DayZenith ("Jour sans HDRI : zénith", Color) = (0.26, 0.46, 0.82, 1)
        _DayHorizon ("Jour sans HDRI : horizon", Color) = (0.74, 0.8, 0.9, 1)
        _Night ("Nuit (0 = jour, 0,5 = crépuscule, 1 = nuit)", Range(0, 1)) = 0
        _DuskZenith ("Crépuscule : zénith", Color) = (0.17, 0.2, 0.42, 1)
        _DuskHorizon ("Crépuscule : horizon côté soleil", Color) = (1, 0.56, 0.3, 1)
        _DuskAway ("Crépuscule : horizon à l'opposé", Color) = (0.5, 0.42, 0.56, 1)
        _NightZenith ("Nuit : zénith", Color) = (0.008, 0.014, 0.045, 1)
        _NightHorizon ("Nuit : horizon (= brouillard)", Color) = (0.045, 0.06, 0.11, 1)
        _SunDir ("Direction du soleil couchant", Vector) = (0.63, 0.16, 0.75, 0)
        _MoonDir ("Direction de la lune", Vector) = (-0.76, 0.59, -0.28, 0)
        _MoonColor ("Couleur de la lune", Color) = (1, 0.96, 0.88, 1)
        _MoonSize ("Diamètre de la lune (degrés)", Range(0.5, 8)) = 3
        _StarDensity ("Densité d'étoiles", Range(0, 1)) = 0.12
        _StarBrightness ("Éclat des étoiles", Range(0, 10)) = 3
        _StarScale ("Finesse du champ d'étoiles", Range(40, 400)) = 150
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half4 _MainTex_HDR;
            half4 _Tint;
            half _Exposure;
            float _Rotation;
            float _HasTexture;
            half4 _DayZenith, _DayHorizon;
            float _Night;
            half4 _DuskZenith, _DuskHorizon, _DuskAway;
            half4 _NightZenith, _NightHorizon;
            float4 _SunDir, _MoonDir;
            half4 _MoonColor;
            float _MoonSize, _StarDensity, _StarBrightness, _StarScale;

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 texcoord : TEXCOORD0; // direction dans l'HDRI (avant rotation)
                float3 worldDir : TEXCOORD1; // direction dans la scène
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 RotateAroundYInDegrees(float3 v, float degrees)
            {
                float alpha = degrees * UNITY_PI / 180.0;
                float s, c;
                sincos(alpha, s, c);
                float2x2 m = float2x2(c, -s, s, c);
                return float3(mul(m, v.xz), v.y).xzy;
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                // Comme Skybox/Panoramic : la sphère du ciel est tournée, l'HDRI est lu avec la direction d'origine.
                float3 rotated = RotateAroundYInDegrees(v.vertex.xyz, _Rotation);
                o.vertex = UnityObjectToClipPos(rotated);
                o.texcoord = v.vertex.xyz;
                o.worldDir = rotated;
                return o;
            }

            float2 ToRadialCoords(float3 coords)
            {
                float3 n = normalize(coords);
                float latitude = acos(n.y);
                float longitude = atan2(n.z, n.x);
                float2 sphereCoords = float2(longitude, latitude) * float2(0.5 / UNITY_PI, 1.0 / UNITY_PI);
                return float2(0.5, 1.0) - sphereCoords;
            }

            float Hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            // Étoiles : au plus une par cellule d'une grille 3D traversée par la sphère du ciel, loin des bords de la
            // cellule (jamais coupée). Taille minimale d'un pixel (fw = empreinte du pixel, calculée hors des branches) :
            // pas de scintillement parasite quand la caméra bouge.
            half3 Stars(float3 p, float fw)
            {
                float3 cell = floor(p);
                float present = step(1.0 - _StarDensity, Hash13(cell + 17.0));
                float3 h = Hash33(cell);
                float3 starPos = cell + 0.25 + 0.5 * h;
                float d = length(p - starPos);
                float radius = 0.05 + 0.1 * h.x * h.x;
                float core = saturate(1.0 - d / (radius + fw));
                core *= core;
                float twinkle = 0.7 + 0.3 * sin(_Time.y * (1.5 + 3.5 * h.y) + h.z * 40.0);
                float magnitude = 0.15 + 0.85 * h.x * h.x * h.x;
                half3 tint = lerp(half3(0.72, 0.83, 1.0), half3(1.0, 0.86, 0.68), h.z);
                return tint * (present * core * twinkle * magnitude * _StarBrightness);
            }

            // Lune : disque (bord assombri, quelques mers) et halo. angle = écart à la lune (degrés), fw = son empreinte.
            half3 Moon(float3 dir, float3 m, float angle, float fw)
            {
                float radius = _MoonSize * 0.5;
                float disc = saturate((radius - angle) / fw + 0.5);
                half3 color = 0;
                if (disc > 0.0)
                {
                    float3 t = normalize(cross(m, abs(m.y) < 0.99 ? float3(0, 1, 0) : float3(1, 0, 0)));
                    float3 b = cross(t, m);
                    float2 uv = float2(dot(dir, t), dot(dir, b)) / sin(radians(radius));
                    float r2 = saturate(dot(uv, uv));
                    float limb = 0.62 + 0.38 * sqrt(1.0 - r2);
                    float maria = 1.0 - 0.22 * exp(-dot(uv - float2(-0.28, 0.22), uv - float2(-0.28, 0.22)) * 7.0)
                                      - 0.16 * exp(-dot(uv - float2(0.25, -0.1), uv - float2(0.25, -0.1)) * 10.0)
                                      - 0.12 * exp(-dot(uv - float2(0.05, 0.42), uv - float2(0.05, 0.42)) * 14.0);
                    color = _MoonColor.rgb * (disc * limb * maria * 2.2);
                }
                float halo = 0.12 * exp(-angle / max(radius * 2.0, 1e-3)) + 0.012 * exp(-angle / max(radius * 10.0, 1e-3));
                return color + _MoonColor.rgb * halo;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 dir = normalize(i.worldDir);
                float up = dir.y;
                float h = saturate(up);
                float n = saturate(_Night);
                // Dérivées hors des branches (étoiles et bord de la lune).
                float3 starP = dir * _StarScale;
                float starFw = max(length(fwidth(starP)), 1e-4);
                float3 moonDir = normalize(_MoonDir.xyz);
                float moonAngle = degrees(acos(clamp(dot(dir, moonDir), -1.0, 1.0)));
                float moonFw = max(fwidth(moonAngle), 1e-4);

                // Jour.
                half3 day = 0;
                if (n < 0.5)
                {
                    if (_HasTexture > 0.5)
                    {
                        // HDRI importé sans mipmaps : lecture au niveau 0 (aucune dérivée dans une branche).
                        half4 tex = tex2Dlod(_MainTex, float4(ToRadialCoords(i.texcoord), 0.0, 0.0));
                        day = DecodeHDR(tex, _MainTex_HDR) * _Tint.rgb * unity_ColorSpaceDouble.rgb * _Exposure;
                    }
                    else
                    {
                        day = lerp(_DayHorizon.rgb, _DayZenith.rgb, pow(h, 0.6));
                    }
                }

                // Crépuscule : horizon orangé du côté du soleil couchant, violacé à l'opposé.
                half3 dusk = 0;
                if (n > 0.0 && n < 1.0)
                {
                    float2 flat = dir.xz / max(length(dir.xz), 1e-4);
                    float2 sunFlat = _SunDir.xz / max(length(_SunDir.xz), 1e-4);
                    float facing = saturate(dot(flat, sunFlat) * 0.5 + 0.5);
                    half3 horizon = lerp(_DuskAway.rgb, _DuskHorizon.rgb, facing * facing);
                    dusk = lerp(horizon, _DuskZenith.rgb, pow(h, 0.45));
                    dusk += _DuskHorizon.rgb * (0.6 * pow(1.0 - h, 8.0) * pow(facing, 4.0));
                }

                // Nuit.
                half3 nightCol = 0;
                if (n > 0.5)
                {
                    nightCol = lerp(_NightHorizon.rgb, _NightZenith.rgb, pow(h, 0.4));
                    nightCol += _MoonColor.rgb * (0.035 * pow(saturate(dot(dir, moonDir) * 0.5 + 0.5), 6.0) * (1.0 - h));
                    nightCol += Stars(starP, starFw) * smoothstep(0.02, 0.22, up);
                    nightCol += Moon(dir, moonDir, moonAngle, moonFw) * smoothstep(-0.02, 0.02, up);
                }

                half3 color = n <= 0.5 ? lerp(day, dusk, n * 2.0) : lerp(dusk, nightCol, n * 2.0 - 1.0);
                return half4(color, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
