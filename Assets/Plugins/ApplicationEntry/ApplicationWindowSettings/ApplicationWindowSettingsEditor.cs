#if UNITY_EDITOR
using Plugins.ApplicationEntry.ApplicationWindowSettings;
using UnityEditor;

    namespace Components.ThisApplication
    {
        [CustomEditor(typeof(ApplicationWindowSettings))]
        [CanEditMultipleObjects]
        public class ApplicationWindowSettingsEditor : Editor
        {
            SerializedProperty customTitleBar;
            SerializedProperty startFullscreen;

            void OnEnable()
            {
                customTitleBar = serializedObject.FindProperty("customTitleBar");
                startFullscreen = serializedObject.FindProperty("startFullscreen");
            }

            
            public override void OnInspectorGUI()
            {
                serializedObject.Update();
                
                EditorGUILayout.PropertyField(customTitleBar);
                EditorGUILayout.PropertyField(startFullscreen);

                serializedObject.ApplyModifiedProperties();
            }
        }
    }
#endif
