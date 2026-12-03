using System;
using System.IO;
using MDPro3.BattleSpirits;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MDPro3.CrossOverEditor
{
    // External art remains user-replaceable. Seed missing files from reviewed packaged art.
    [InitializeOnLoad]
    internal sealed class CrossOverPictureInstaller : IPostprocessBuildWithReport
    {
        static CrossOverPictureInstaller() => EditorApplication.delayCall += InstallEditorArt;
        public int callbackOrder => 0;

        [MenuItem("Tools/Battle Spirits/Install missing external pictures")]
        private static void InstallEditorArt()
        {
            string project = Directory.GetParent(Application.dataPath).FullName;
            Install(project);
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.StandaloneWindows64)
                Install(Path.GetDirectoryName(report.summary.outputPath));
        }

        private static void Install(string target)
        {
            string source = Path.Combine(Application.streamingAssetsPath, "BattleSpirits");
            if (!File.Exists(Path.Combine(source,"cards.json"))) return;
            BattleCatalog.Initialize(source);
            string art = Path.Combine(target,"Picture","Art"), closeup=Path.Combine(target,"Picture","Closeup");
            Directory.CreateDirectory(art);
            Directory.CreateDirectory(closeup);
            foreach(var card in BattleCatalog.Cards)
            {
                string input=Path.Combine(source,card.artPath);
                string output=Path.Combine(art,card.id+".png");
                if(!File.Exists(output))
                {
                    if(Path.GetExtension(input).Equals(".png",StringComparison.OrdinalIgnoreCase)) CopyNew(input,output);
                    else
                    {
                        var image=new Texture2D(2,2);
                        try
                        {
                            if(!image.LoadImage(File.ReadAllBytes(input))) throw new IOException("Invalid face: "+input);
                            WriteNew(output,stream=> {var bytes=image.EncodeToPNG();stream.Write(bytes,0,bytes.Length);});
                        }
                        finally { UnityEngine.Object.DestroyImmediate(image); }
                    }
                }
                string silhouette=Path.Combine(source,"standees",card.id+".png");
                string external=Path.Combine(closeup,card.id+".png");
                if(File.Exists(silhouette) && !File.Exists(external)) CopyNew(silhouette,external);
            }
        }

        private static void CopyNew(string source,string destination)
        {
            WriteNew(destination,output=> {using var input=File.OpenRead(source);input.CopyTo(output);});
        }
        private static void WriteNew(string destination,Action<FileStream> write)
        {
            string temp=destination+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) write(stream);
                try { File.Move(temp,destination); }
                catch(IOException) when(File.Exists(destination)) { }
            }
            finally { if(File.Exists(temp)) File.Delete(temp); }
        }
    }
}
