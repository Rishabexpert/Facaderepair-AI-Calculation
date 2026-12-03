#if UNITY_EDITOR
using Plugins.ApplicationEntry.EntrySceneLoader;
using UnityEditor;

    namespace Components.Entry
    {
        [CustomEditor(typeof(EntrySceneLoader))]
        [CanEditMultipleObjects]
        public class EntrySceneLoaderEditor : Editor
        {
            SerializedProperty sceneToLoad;
            SerializedProperty entryUI;
            SerializedProperty blackScreen;

            void OnEnable()
            {
                sceneToLoad = serializedObject.FindProperty("sceneToLoad");
                entryUI = serializedObject.FindProperty("entryUI");
                blackScreen = serializedObject.FindProperty("blackScreen");
            }

            public override void OnInspectorGUI()
            {
                serializedObject.Update();
                
                EditorGUILayout.PropertyField(sceneToLoad);
                EditorGUILayout.PropertyField(entryUI);
                EditorGUILayout.PropertyField(blackScreen);

                serializedObject.ApplyModifiedProperties();
            }
        }
    }
#endif
