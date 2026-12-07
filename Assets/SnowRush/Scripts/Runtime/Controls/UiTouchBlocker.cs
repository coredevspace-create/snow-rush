using System.Collections.Generic;
using UnityEngine;

namespace SnowRush.Controls
{
    /// <summary>
    /// Zones de l'écran occupées par des boutons de l'interface pendant la partie (pause...) :
    /// un doigt qui se pose dedans ne pilote pas le rider. L'interface déclare ses zones à chaque image.
    /// Coordonnées en pixels d'écran, origine en bas à gauche (comme les doigts).
    /// </summary>
    public static class UiTouchBlocker
    {
        private struct Zone
        {
            public Rect Rect;
            public int Frame;
        }

        private static readonly Dictionary<int, Zone> Zones = new Dictionary<int, Zone>();

        /// <summary>Déclare (ou met à jour) une zone pour cette image. Une zone non redéclarée expire.</summary>
        public static void Declare(int id, Rect screenRectBottomLeft)
        {
            Zones[id] = new Zone { Rect = screenRectBottomLeft, Frame = Time.frameCount };
        }

        /// <summary>Déclare une zone donnée en coordonnées d'interface (origine en haut à gauche, pixels).</summary>
        public static void DeclareGuiRect(int id, Rect guiRect)
        {
            Declare(id, new Rect(guiRect.x, Screen.height - guiRect.yMax, guiRect.width, guiRect.height));
        }

        public static void Clear() => Zones.Clear();

        public static bool Contains(Vector2 screenPosition)
        {
            int frame = Time.frameCount;
            foreach (var zone in Zones.Values)
            {
                if (frame - zone.Frame > 2) continue;
                if (zone.Rect.Contains(screenPosition)) return true;
            }
            return false;
        }
    }
}
