using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MDPro3.CoreDuel
{
    public sealed class CopyCoreDuelCardArt : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneWindows64
                && report.summary.platform != BuildTarget.StandaloneLinux64)
                return;

            var source = Path.GetDirectoryName(Application.dataPath);
            var target = Path.GetDirectoryName(Path.GetFullPath(report.summary.outputPath));
            if (string.Equals(source, target, StringComparison.OrdinalIgnoreCase))
                return;

            CopyPictures(source, target, Program.PATH_ART, "*.jpg");
            CopyPictures(source, target, Program.PATH_CLOSEUP, "*.png");
            CopyPictures(source, target, Program.PATH_OVER_FRAME, "*.png");
            CopyPictures(source, target, Program.PATH_OVER_FRAME, "*.jpg");
        }

        private static void CopyPictures(string source, string target, string folder, string filter)
        {
            var pictures = Path.Combine(source, folder);
            if (!Directory.Exists(pictures))
                return;

            foreach (var file in Directory.EnumerateFiles(pictures, filter))
            {
                var name = Path.GetFileName(file);
                if (!name.StartsWith("26R", StringComparison.Ordinal))
                    continue;

                var output = Path.Combine(target, folder);
                Directory.CreateDirectory(output);
                File.Copy(file, Path.Combine(output, name), true);
            }
        }
    }
}
