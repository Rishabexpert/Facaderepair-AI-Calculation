using UnityEngine;
using WindowsImport.User32;

namespace Plugins.ApplicationEntry.ApplicationWindowSettings
{
    /// <summary>
    /// Utility to control the application's boot behaviour
    /// </summary>
    [AddComponentMenu("Application/Application Window Settings")]
    [DisallowMultipleComponent]
    public class ApplicationWindowSettings : MonoBehaviour
    {
        // Some application window settings, to control boot behaviour
        [SerializeField] public bool customTitleBar;
        [SerializeField] public bool startFullscreen;
        
        // Boot as a 1/3rd screen size borderless window as a fancy splash screen
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        public static void InitializeOnLoad()
        {
            // Ignore editor.
            if (Application.isEditor) return;
            
            // Remove all resolution data from previous runs, to prevent unity forcing full screen at start on subsequent runs.
            PlayerPrefs.DeleteAll();
            
            // Set the reference to the application window
            User32.SetApplicationWindowData();
            
            // Make it a frameless one
            User32.SetFramelessWindow();
            
            // Calculate the 1/3rd windows size
            var windowSize = new Vector2Int
            {
                x = Mathf.RoundToInt(Display.main.systemWidth * (1f/3f)),
                // Keep the images 12:9 aspect ratio
                y = Mathf.RoundToInt((Display.main.systemWidth * (1f/3f)) / 8 * 5.27f)
            };
            
            // Calculate the application window coordinates to put it in the dead middle
            var windowPosition = new Vector2
            {
                x = Display.main.systemWidth / 2f - windowSize.x / 2f,
                y = Display.main.systemHeight / 2f - windowSize.y / 2f
            };
            
            // Move and resize the window according to the calculated data
            User32.MoveWindowPositionAbsolute(windowPosition, windowSize.x, windowSize.y);
        }

        // We want this object to persist beyond the entry scene
        private void Awake()
        {
            DontDestroyOnLoad(this);
        }

        private void OnApplicationQuit()
        {
            // Remove all resolution data from previous runs, to prevent unity forcing full screen at start on subsequent runs.
            PlayerPrefs.DeleteAll();
        }

        /// <summary>
        /// Switches the application window from fullscreen to maximized window, or reverse, depending on its current state
        /// </summary>
        public void SwitchFullscreen()
        {
            if (Application.isEditor) return;
            
            if (startFullscreen)
            {
                if (!customTitleBar) User32.SetFramedWindow();
                if (customTitleBar) User32.SetFramelessWindow();
                User32.MaximizeWindow();
                if (customTitleBar) User32.MoveWindowPositionAbsolute(Vector2.zero, Display.main.systemWidth, Display.main.systemHeight - 40);
                startFullscreen = false;
            }
            else
            {
                User32.SetFramelessWindow();
                User32.MaximizeWindow();
                startFullscreen = true;
            }
        }
    }
}