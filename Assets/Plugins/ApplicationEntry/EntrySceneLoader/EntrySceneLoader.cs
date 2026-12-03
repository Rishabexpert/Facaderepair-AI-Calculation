using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using WindowsImport.User32;

namespace Plugins.ApplicationEntry.EntrySceneLoader
{
    [AddComponentMenu("Entry/Entry Scene Loader")]
    public class EntrySceneLoader : MonoBehaviour
    {
        // The main scene to load in to
        [SerializeField] private int sceneToLoad;
        
        // The splashscreen entry UI
        [SerializeField] private GameObject entryUI;
        
        // A object containing a fully black UI
        [SerializeField] private GameObject blackScreen;
        
        // A reference field to the application window settings
        private ApplicationWindowSettings.ApplicationWindowSettings _applicationWindowSettings;

        private void Awake()
        {
            // Set the application window settings reference to the one and only instance available
            _applicationWindowSettings = (ApplicationWindowSettings.ApplicationWindowSettings)FindAnyObjectByType(typeof(ApplicationWindowSettings.ApplicationWindowSettings));
        }

        private void Start()
        {
            // Start loading the main scene asynchronously
            var sceneHandle = SceneManager.LoadSceneAsync(sceneToLoad, LoadSceneMode.Additive);
            // When it finished loading, set the screen to black, and resize the application window
            if (sceneHandle != null) 
                sceneHandle.completed += WaitForSceneHandle;
        }

        private void WaitForSceneHandle(AsyncOperation sceneHandle)
        {
            SceneManager.SetActiveScene(SceneManager.GetSceneByBuildIndex(1));
            
            // Set the screen to black
            blackScreen.SetActive(true);
            entryUI.SetActive(false);
            // Resize the application window
            StartCoroutine(ResizeWindowDelayed());
        }

        private IEnumerator ResizeWindowDelayed()
        {
            // Wait 2 frames, so the splashscreen window becomes black for 1 frame, and the application window is black during the resize
            for (var i = 0; i < 2; i++) yield return null;

            // Resize the application window
            // Don't do this in the editor
            if (!Application.isEditor)
            {
                if (!_applicationWindowSettings.customTitleBar && !_applicationWindowSettings.startFullscreen) User32.SetFramedWindow();

                if (_applicationWindowSettings.startFullscreen)
                {
                    _applicationWindowSettings.SwitchFullscreen();
                    User32.MaximizeWindow();
                }
                else
                {
                    User32.MaximizeWindow();
                    if (_applicationWindowSettings.customTitleBar) User32.MoveWindowPositionAbsolute(Vector2.zero, Display.main.systemWidth, Display.main.systemHeight - 40);
                }
            }

            // Unload the entry scene, the application will remain black until this completes. Because the entry scene is very very small, it should unload within the 1 frame, unless it was booted on a potato or slow virtual environment
            SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(0));
        }
    }
}