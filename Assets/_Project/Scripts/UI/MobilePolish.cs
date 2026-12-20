using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BoardGames.UI
{
    public class MobilePolish : MonoBehaviour
    {
        public bool isMainMenu = false;

        private void Update()
        {
            bool backPressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                backPressed = true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape))
                backPressed = true;
#endif
            if (!backPressed) return;

            GameFeedback.PlayClick();

            if (isMainMenu)
            {
                Application.Quit();
            }
            else
            {
                // Повертаємось у головне меню (або знищуємо UI поточної гри)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        // Автоматичний відступ зверху для Safe Area (чубчик / камера-дірочка)
        public static void ApplyTopSafeArea(RectTransform canvasRoot, float extraPadding = 0f)
        {
            if (canvasRoot == null || Screen.height <= 0) return;

            Rect safe = Screen.safeArea;
            float topCutoutPx = Screen.height - (safe.y + safe.height);
            if (topCutoutPx <= 1f && extraPadding <= 0f) return;

            // Переводимо пікселі вирізу у координати Canvas (орієнтир 1920px висоти)
            float scaleFactor = 1920f / Screen.height;
            float offset = (topCutoutPx * scaleFactor) + extraPadding;

            canvasRoot.offsetMax = new Vector2(canvasRoot.offsetMax.x, -offset);
        }
    }
}