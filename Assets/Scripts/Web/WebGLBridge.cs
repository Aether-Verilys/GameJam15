using System.Runtime.InteropServices;
using UnityEngine;

namespace GameJam.Web
{
    /// <summary>
    /// Safe C# wrapper for browser APIs when running in WebGL (falls back gracefully in Editor/Standalone).
    /// </summary>
    public static class WebGLBridge
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int GameJam_IsMobileDevice();

        [DllImport("__Internal")]
        private static extern void GameJam_CopyToClipboard(string text);

        [DllImport("__Internal")]
        private static extern void GameJam_ToggleFullscreen();
#endif

        public static bool IsWebGL
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

        public static bool IsMobileBrowser()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return GameJam_IsMobileDevice() == 1;
#else
            return Application.isMobilePlatform;
#endif
        }

        public static void CopyToClipboard(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            GameJam_CopyToClipboard(text);
#else
            GUIUtility.systemCopyBuffer = text;
#endif
        }

        public static void ToggleFullscreen()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            GameJam_ToggleFullscreen();
#else
            Screen.fullScreen = !Screen.fullScreen;
#endif
        }
    }
}
