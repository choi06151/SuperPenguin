using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SkyCastle.EditorTools
{
    public static class BuildWeb
    {
        /// <summary>itch.io 업로드용 Web 빌드. 결과 폴더: Build/Web</summary>
        [MenuItem("SkyCastle/Web 빌드 (itch.io)")]
        public static void Build()
        {
            PlayerSettings.productName = "SkyCastle";
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true; // itch.io에서 로딩이 멈추지 않도록

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/01_Scenes/Login.unity", "Assets/01_Scenes/Game.unity" },
                locationPathName = "Build/Web",
                target = BuildTarget.WebGL,
            });
            Debug.Log($"BUILD {report.summary.result} errors={report.summary.totalErrors} size={report.summary.totalSize / 1048576}MB");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
            }
        }
    }
}
