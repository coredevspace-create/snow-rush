using System;
using System.Collections.Generic;
using SnowRush.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Post-traitement de la scène, un profil par niveau de qualité du jeu (voir <see cref="GraphicsQuality"/>) :
    ///   - BASSE (sans HDR) : étalonnage des couleurs et vignette seulement (presque gratuit : une table de couleurs) ;
    ///   - MOYENNE (HDR) : tonemapping ACES + bloom léger à basse résolution ;
    ///   - HAUTE (HDR) : tonemapping ACES + bloom plus fin et léger flou de mouvement.
    /// MOYENNE et HAUTE ont donc le même rendu des couleurs.
    /// Les composants URP sont retrouvés par leur nom et réglés par leurs champs sérialisés : un effet absent de la
    /// version d'URP installée est signalé dans la console et ignoré, sans erreur de compilation.
    /// Une « ambiance » (<see cref="Look"/>) décrit les réglages communs : jour aujourd'hui, nuit pour la map Nuit.
    /// </summary>
    internal static class PostProcessLooks
    {
        internal struct Look
        {
            public string Name;
            public float Exposure, Contrast, Saturation;
            public float Temperature, Tint;
            public Color SplitShadows, SplitHighlights;
            public float SplitBalance;
            public float BloomThreshold, BloomIntensity, BloomScatter;
            public float Vignette;
            public float MotionBlur;
        }

        /// <summary>Jour : neige blanche mais pas brûlée, ombres légèrement bleutées, hautes lumières un peu chaudes.</summary>
        public static Look Day => new Look
        {
            Name = "Day",
            Exposure = -0.15f, Contrast = 14f, Saturation = 8f,
            Temperature = -6f, Tint = 2f,
            SplitShadows = new Color(0.44f, 0.5f, 0.6f), SplitHighlights = new Color(0.56f, 0.52f, 0.48f), SplitBalance = 0f,
            BloomThreshold = 1.15f, BloomIntensity = 0.4f, BloomScatter = 0.62f,
            Vignette = 0.2f,
            MotionBlur = 0.16f,
        };

        /// <summary>
        /// Nuit : image un peu éclaircie (la neige au clair de lune reste lisible), désaturée et bleutée, hautes lumières
        /// chaudes (projecteurs), bloom plus généreux sur les lampes, vignette plus marquée.
        /// </summary>
        public static Look Night => new Look
        {
            Name = "Night",
            Exposure = 0.35f, Contrast = 18f, Saturation = -12f,
            Temperature = -16f, Tint = 4f,
            SplitShadows = new Color(0.36f, 0.44f, 0.62f), SplitHighlights = new Color(0.62f, 0.54f, 0.44f), SplitBalance = -10f,
            BloomThreshold = 0.85f, BloomIntensity = 0.9f, BloomScatter = 0.7f,
            Vignette = 0.32f,
            MotionBlur = 0.16f,
        };

        /// <summary>
        /// Crée (ou met à jour) les profils et l'objet « PostProcessing » de la scène : trois volumes (un par niveau de
        /// qualité) pour <paramref name="look"/>, et trois de plus pour la nuit si <paramref name="night"/> est donné.
        /// </summary>
        public static QualityVolumes Build(Look look, Look? night = null)
        {
            EditorFolders.Ensure(SnowRushProjectSetup.RenderingFolder);
            var root = new GameObject("PostProcessing");
            var volumes = BuildVolumes(root.transform, look, "");
            var nightVolumes = night.HasValue ? BuildVolumes(root.transform, night.Value, "_Nuit") : new GameObject[0];
            var switcher = root.AddComponent<QualityVolumes>();
            var so = new SerializedObject(switcher);
            Assign(so.FindProperty("volumes"), volumes);
            Assign(so.FindProperty("nightVolumes"), nightVolumes);
            so.ApplyModifiedPropertiesWithoutUndo();
            // Dans l'éditeur (hors Play), seul le volume de jour du niveau actuel est visible.
            for (int i = 0; i < volumes.Length; i++) volumes[i].SetActive(i == GraphicsQuality.Current);
            foreach (var go in nightVolumes) go.SetActive(false);
            return switcher;
        }

        private static GameObject[] BuildVolumes(Transform root, Look look, string suffix)
        {
            var volumes = new GameObject[3];
            for (int tier = 0; tier < 3; tier++)
            {
                var profile = BuildProfile(look, tier);
                var go = new GameObject("PostProcess_" + GraphicsQuality.Labels[tier] + suffix);
                go.transform.SetParent(root, false);
                var volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = profile;
                volumes[tier] = go;
            }
            return volumes;
        }

        private static void Assign(SerializedProperty list, GameObject[] values)
        {
            if (list == null) return;
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static VolumeProfile BuildProfile(Look look, int tier)
        {
            string path = $"{SnowRushProjectSetup.RenderingFolder}/PostProcess_{look.Name}_{(tier == 0 ? "Low" : tier == 1 ? "Medium" : "High")}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            bool hdr = tier >= GraphicsQuality.Medium; // profils URP MOYENNE et HAUTE : HDR actif
            bool high = tier == GraphicsQuality.High;

            // Tonemapping ACES seulement avec le HDR ; sur une image déjà limitée à 1 (BASSE), il la ternirait.
            var tone = Component(profile, "Tonemapping", true);
            Set(tone, "mode", hdr ? 2 : 0); // 0 = aucun, 2 = ACES

            var color = Component(profile, "ColorAdjustments", true);
            // Sans HDR, baisser l'exposition après coup griserait le blanc déjà saturé : exposition neutre en BASSE.
            Set(color, "postExposure", hdr ? look.Exposure : 0f);
            Set(color, "contrast", hdr ? look.Contrast : look.Contrast * 0.6f);
            Set(color, "saturation", look.Saturation);

            var white = Component(profile, "WhiteBalance", true);
            Set(white, "temperature", look.Temperature);
            Set(white, "tint", look.Tint);

            var split = Component(profile, "SplitToning", true);
            Set(split, "shadows", look.SplitShadows);
            Set(split, "highlights", look.SplitHighlights);
            Set(split, "balance", look.SplitBalance);

            var vignette = Component(profile, "Vignette", true);
            Set(vignette, "intensity", look.Vignette);
            Set(vignette, "smoothness", 0.45f);

            var bloom = Component(profile, "Bloom", hdr);
            if (bloom != null)
            {
                Set(bloom, "threshold", look.BloomThreshold);
                Set(bloom, "intensity", high ? look.BloomIntensity : look.BloomIntensity * 0.8f);
                Set(bloom, "scatter", look.BloomScatter);
                Set(bloom, "highQualityFiltering", false);
                Set(bloom, "downscale", high ? 0 : 1, optional: true);   // 0 = moitié, 1 = quart de la résolution
                Set(bloom, "maxIterations", high ? 6 : 4, optional: true);
            }

            // Flou de mouvement : HAUTE seulement, et seulement si URP sait exclure le rider (mode caméra + objets).
            var blur = Component(profile, "MotionBlur", high && look.MotionBlur > 0f);
            if (blur != null && !Set(blur, "mode", 1, optional: true)) // 1 = caméra et objets
            {
                Debug.Log("[SnowRush] Flou de mouvement non activé : cette version d'URP ne propose pas le mode « caméra et objets » " +
                          "(le rider serait flou).");
                Remove(profile, blur);
                blur = null;
            }
            if (blur != null)
            {
                Set(blur, "intensity", look.MotionBlur);
                Set(blur, "clamp", 0.03f);
                Set(blur, "quality", 0); // basse qualité : suffisant pour un flou léger
            }

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ------------------------------------------------------------------ Outils

        private static Type UrpType(string name)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = assembly.GetType("UnityEngine.Rendering.Universal." + name, false);
                if (t != null && typeof(VolumeComponent).IsAssignableFrom(t)) return t;
            }
            return null;
        }

        /// <summary>Retrouve, ajoute ou retire (selon <paramref name="present"/>) un effet du profil.</summary>
        private static VolumeComponent Component(VolumeProfile profile, string typeName, bool present)
        {
            var type = UrpType(typeName);
            if (type == null)
            {
                if (present) Debug.LogWarning($"[SnowRush] Effet URP « {typeName} » introuvable : ignoré.");
                return null;
            }
            VolumeComponent found = null;
            foreach (var c in profile.components)
                if (c != null && c.GetType() == type) { found = c; break; }
            if (!present)
            {
                if (found != null) Remove(profile, found);
                return null;
            }
            if (found == null)
            {
                found = profile.Add(type, true);
                found.name = typeName;
                found.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(found, profile);
            }
            found.active = true;
            return found;
        }

        private static void Remove(VolumeProfile profile, VolumeComponent component)
        {
            profile.components.Remove(component);
            UnityEngine.Object.DestroyImmediate(component, true);
            EditorUtility.SetDirty(profile);
        }

        /// <summary>
        /// Règle un paramètre de volume (valeur + case « override ») par son nom sérialisé.
        /// Renvoie false si le paramètre n'existe pas (version d'URP différente).
        /// </summary>
        private static bool Set(VolumeComponent component, string parameter, object value, bool optional = false)
        {
            if (component == null) return false;
            var so = new SerializedObject(component);
            var p = so.FindProperty(parameter);
            var v = p?.FindPropertyRelative("m_Value");
            var o = p?.FindPropertyRelative("m_OverrideState");
            if (v == null || o == null)
            {
                if (!optional) Debug.LogWarning($"[SnowRush] Paramètre « {parameter} » introuvable dans {component.GetType().Name} : ignoré.");
                return false;
            }
            switch (value)
            {
                case float f: v.floatValue = f; break;
                case int i:
                    if (v.propertyType == SerializedPropertyType.Float) v.floatValue = i;
                    else v.intValue = i;
                    break;
                case bool b: v.boolValue = b; break;
                case Color c: v.colorValue = c; break;
                default: return false;
            }
            o.boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(component);
            return true;
        }
    }
}
