using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace VRMarksman.Editor
{
    public static class BatchBuild
    {
        [MenuItem("VR Marksman/Build Windows")]
        public static void BuildWindows()
        {
            string output = "Builds/VR_Marksman/VR_Marksman.exe";
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Shooting_Range.unity" },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("VR Marksman build failed: " + report.summary.totalErrors + " errors");

            Debug.Log("Windows build created at " + output);
        }

        public static void BatchBuildWindows()
        {
            BuildWindows();
        }
    }
}
