// Assets/Editor/AndroidBuildScript.cs
//
// CI entry point for building the Android APK from the command line.
// Called by .github/workflows/android-release.yml:
//
//   unity-editor -batchmode -nographics -projectPath /project \
//     -buildTarget Android \
//     -executeMethod CoffeeShop.EditorTools.AndroidBuildScript.BuildAndroidAPK
//
// Output: build/Android/CoffeeShop.apk, signed with Unity's debug keystore
// (fine for sideload testing; a release keystore is needed for Google Play).
//
// Lives under an "Editor" folder so it compiles into the editor assembly
// only and is never included in the game itself.

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CoffeeShop.EditorTools
{
    public static class AndroidBuildScript
    {
        // Output path relative to the project root. The workflow uploads
        // build/Android/*.apk as the CoffeeShop-Android-APK artifact.
        private const string OutputDir = "build/Android";
        private const string OutputFile = "CoffeeShop.apk";

        public static void BuildAndroidAPK()
        {
            try
            {
                Build();
            }
            catch (Exception e)
            {
                Debug.LogError("Android build threw an exception: " + e);
                EditorApplication.Exit(1);
            }
        }

        private static void Build()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTarget.Android))
                {
                    Debug.LogError("Could not switch the active build target to Android.");
                    EditorApplication.Exit(1);
                    return;
                }
            }

            // Produce an .apk (not an .aab) for direct sideloading.
            EditorUserBuildSettings.buildAppBundle = false;

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogWarning("No enabled scenes in Editor Build Settings - " +
                                 "falling back to all scenes found under Assets.");
                scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" })
                    .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
                    .OrderBy(path => path.Contains("/Scenes/") ? 0 : 1)
                    .ThenBy(path => path, StringComparer.Ordinal)
                    .ToArray();
            }

            if (scenes.Length == 0)
            {
                Debug.LogError("No scenes found in the project - nothing to build.");
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log("Building Android APK with scenes: " + string.Join(", ", scenes));

            Directory.CreateDirectory(OutputDir);
            string outputPath = Path.Combine(OutputDir, OutputFile);
            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("Android build FAILED: " + summary.result +
                               " (" + summary.totalErrors + " error(s), " +
                               summary.totalWarnings + " warning(s)).");
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log("Android build succeeded: " + outputPath +
                      " (" + summary.totalSize + " bytes). Output: " +
                      summary.outputPath);

            // Exit the editor explicitly. Run #15 (CI) proved that without
            // this - and without "-quit" on the command line - a SUCCESSFUL
            // build leaves the editor alive in its normal editor loop
            // (startup indexing, Licensing heartbeats) and the CI job burns
            // its whole timeout although the APK is already written. Fail
            // paths above already call Exit(1).
            EditorApplication.Exit(0);
        }
    }
}
