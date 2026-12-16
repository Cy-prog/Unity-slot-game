#if UNITY_EDITOR
using System.IO;
using SlotGame.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SlotGame.Editor
{
    /// <summary>
    /// Editor utilities for validating scene wiring and triggering one-click WebGL builds
    /// directly into the assignment-required /Build/WebGL output folder.
    /// </summary>
    public static class SlotBuildHelper
    {
        private const string WebGLOutputDir = "Build/WebGL";
        private const string MainScenePath = "Assets/Scenes/MainSlotScene.unity";

        [MenuItem("Slot Game/Validate Scene References")]
        public static void ValidateSceneReferences()
        {
            SlotMachineController controller = Object.FindObjectOfType<SlotMachineController>();
            if (controller == null)
            {
                Debug.LogError("[SlotBuildHelper] No SlotMachineController found in the active scene.");
                return;
            }

            SerializedObject so = new SerializedObject(controller);
            bool valid = true;
            valid &= CheckProperty(so, "gameConfig");
            valid &= CheckProperty(so, "uiManager");
            valid &= CheckProperty(so, "audioManager");

            SerializedProperty reelsProp = so.FindProperty("reels");
            if (reelsProp == null || reelsProp.arraySize < 3)
            {
                Debug.LogError("[SlotBuildHelper] SlotMachineController requires 3 assigned Reels.");
                valid = false;
            }

            if (valid)
            {
                Debug.Log("[SlotBuildHelper] All SlotMachineController scene references are valid!");
            }
        }

        [MenuItem("Slot Game/Build WebGL (Build/WebGL)")]
        public static void BuildWebGL()
        {
            Directory.CreateDirectory(WebGLOutputDir);

            PlayerSettings.productName = "Lucky Crown Slots";
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = true;

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = WebGLOutputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[SlotBuildHelper] WebGL build succeeded at '{WebGLOutputDir}' ({report.summary.totalSize / (1024f * 1024f):F2} MB).");
            }
            else
            {
                Debug.LogError($"[SlotBuildHelper] WebGL build failed: {report.summary.result}");
            }
        }

        private static bool CheckProperty(SerializedObject so, string propName)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop == null || prop.objectReferenceValue == null)
            {
                Debug.LogError($"[SlotBuildHelper] Missing reference for '{propName}' on SlotMachineController.");
                return false;
            }
            return true;
        }
    }
}
#endif
