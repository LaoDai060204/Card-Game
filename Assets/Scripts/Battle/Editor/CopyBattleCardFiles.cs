using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Battle.Editor
{
    public sealed class CopyBattleCardFiles : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneWindows64 &&
                report.summary.platform != BuildTarget.StandaloneLinux64)
                return;

            var source = Path.GetDirectoryName(Application.dataPath);
            var target = Path.GetDirectoryName(Path.GetFullPath(report.summary.outputPath));
            if (string.Equals(source, target, StringComparison.OrdinalIgnoreCase))
                return;

            CopyFile(source, target, "Data/Cards/catalog.json");
            foreach (var folder in new[] { "Picture/Art", "Picture/Closeup", "Picture/OverFrame" })
            {
                var absolute = Path.Combine(source, folder);
                if (!Directory.Exists(absolute))
                    continue;

                foreach (var file in Directory.EnumerateFiles(absolute))
                {
                    var extension = Path.GetExtension(file).ToLowerInvariant();
                    if (extension == ".png" || extension == ".jpg" || extension == ".jpeg")
                        CopyFile(source, target, Path.Combine(folder, Path.GetFileName(file)));
                }
            }
        }

        private static void CopyFile(string source, string target, string relative)
        {
            var input = Path.Combine(source, relative);
            if (!File.Exists(input))
                return;

            var output = Path.Combine(target, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.Copy(input, output, true);
        }
    }
}
