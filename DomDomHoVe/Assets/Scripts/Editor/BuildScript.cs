using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DomDom.EditorTools
{
    /// <summary>Đóng gói bản chạy Windows: Builds/Windows/DomDomHoVe.exe.</summary>
    public static class BuildScript
    {
        public const string OutputPath = "Builds/Windows/DomDomHoVe.exe";

        [MenuItem("Dom Dom/3. Build Windows")]
        public static void BuildWindows()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { GameBuilder.ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log("[DomDom] Build " + s.result + " – " + s.totalErrors + " lỗi, " + s.totalWarnings + " cảnh báo, "
                + (s.totalSize / (1024f * 1024f)).ToString("0.0") + " MB, " + s.totalTime);
            if (s.result != BuildResult.Succeeded)
            {
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
                throw new Exception("Build thất bại: " + s.result);
            }
        }
    }
}
