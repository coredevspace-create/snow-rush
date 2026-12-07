using UnityEngine;

namespace SnowRush.Controls
{
    /// <summary>
    /// « Touchez l'écran » pour les menus : vrai à l'image où un doigt se pose, où le bouton gauche de la souris
    /// est enfoncé, ou où Espace / Entrée est pressée. Fonctionne avec le nouvel Input System comme avec l'ancien.
    /// </summary>
    public static class ScreenTap
    {
        public static bool PressedThisFrame()
        {
#if SNOWRUSH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            var touchscreen = UnityEngine.InputSystem.Touchscreen.current;
            if (touchscreen != null)
            {
                foreach (var touch in touchscreen.touches)
                    if (touch.press.wasPressedThisFrame) return true;
            }
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            return keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame
                                        || keyboard.numpadEnterKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) return true;
            for (int i = 0; i < Input.touchCount; i++)
                if (Input.GetTouch(i).phase == TouchPhase.Began) return true;
            return false;
#else
            return false;
#endif
        }
    }
}
