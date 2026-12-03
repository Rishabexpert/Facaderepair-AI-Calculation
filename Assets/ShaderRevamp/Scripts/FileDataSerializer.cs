using System;
using System.Collections.Generic;
using System.IO;
using StandaloneFileBrowser;
using UnityEngine;
using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts
{
    /// <summary>
    /// Static serializer class to serialize (save) or de-serialize (load) (.dc) formatted files to or from the local file system.
    /// .dc files use standard JSON formatting and operated on with JsonUtility class.
    /// </summary>
    public static class FileDataSerializer
    {
        [Serializable]
        public class DesignDataContainer
        {
            public long utcTimeStamp;
            public string userName;
            public ProjectSettingsData projectSettingsData;
            public List<WallData> wallSegments;

            public DesignDataContainer(List<WallData> segments)
            {
                utcTimeStamp = DateTime.UtcNow.ToBinary();
                userName = "Default User";
                projectSettingsData = new ProjectSettingsData
                {
                    brickDimensionsMm = new Vector2(MainProgram.MainParameters.wholeBrickLengthMm, MainProgram.MainParameters.brickHeightMm),
                    wallHeightMm = MainProgram.MainParameters.wallHeightMm,
                    mortarThicknessMm = MainProgram.MainParameters.mortarThicknessMm,
                    motionJointThicknessMm = MainProgram.MainParameters.motionJointThicknessMm,
                    globalRevealType = MainProgram.MainParameters.defaultRectCutoutRevealType
                };
                wallSegments = segments;
            }
        }

        public static string SaveDesignToFile(List<WallData> wallSegments, string defaultHierarchyUnsavedLabel,
            string defaultDesignFileName, string extensionName, string dialogHeading)
        {
            var extensions = new[] { new ExtensionFilter(extensionName, "dc") };

            var path = StandaloneFileBrowser
                .StandaloneFileBrowser
                .SaveFilePanel(dialogHeading, "", defaultDesignFileName, extensions);
        
            if (!string.IsNullOrEmpty(path))
            {
                try
                {
                    var container = new DesignDataContainer(wallSegments);
                    var jsonData = JsonUtility.ToJson(container, true);
                    File.WriteAllText(path, jsonData);
                    Debug.Log($"Successfully saved wall segments to {path}");
                    return Path.GetFileNameWithoutExtension(path);
                }
                catch (Exception e)
                {
                    Debug.LogError($"Error saving wall segments: {e.Message}");
                    return defaultHierarchyUnsavedLabel;
                }
            }
            return defaultHierarchyUnsavedLabel;
        }

        /// <summary>
        /// Let a user choose a .dc file from prompt by default to load a design,
        /// but if a direct path is provided, use that instead.
        /// </summary>
        /// <param name="defaultHierarchyUnsavedLabel">Default unsaved file name string for hierarchy UI.</param>
        /// <param name="extensionName">Extension of the file to be loaded.</param>
        /// <param name="dialogHeading">Heading string of the load file dialog.</param>
        /// <param name="fileDirectPath">Direct path to design file, if this is to be used instead.</param>
        /// <returns>Get name of file loaded (without path or extension), and its corresponding data.</returns>
        public static (string, DesignDataContainer) LoadDesignDataFromFile(string defaultHierarchyUnsavedLabel,
            string extensionName, string dialogHeading, string fileDirectPath = null)
        {
            var extensions = new[] { new ExtensionFilter(extensionName, "dc") };

            var paths = string.IsNullOrWhiteSpace(fileDirectPath) ? StandaloneFileBrowser
                .StandaloneFileBrowser.OpenFilePanel(dialogHeading, "", extensions, false)
                    : new []{fileDirectPath};
        
            if (paths.Length > 0 && !string.IsNullOrEmpty(paths[0]))
            {
                try
                {
                    var jsonData = File.ReadAllText(paths[0]);
                    var container = JsonUtility.FromJson<DesignDataContainer>(jsonData);
                    if (container is {wallSegments: not null})
                    {
                        Debug.Log($"Successfully loaded wall segments from {paths[0]}");
                        return (Path.GetFileNameWithoutExtension(paths[0]), container);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"Error loading wall segments: {e.Message}");
                    return (defaultHierarchyUnsavedLabel, null);
                }
            }
            return (defaultHierarchyUnsavedLabel, null);
        }
    }
}