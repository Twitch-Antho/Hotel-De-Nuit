using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Après un build Windows : copie steam_appid.txt (AppID de test 480, ou le vrai plus tard) à côté de l'exe,
    /// pour que Steam démarre quand on lance le jeu hors de Steam (tests).
    /// </summary>
    class SteamBuild : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneWindows64 && report.summary.platform != BuildTarget.StandaloneWindows) return;
            if (!File.Exists("steam_appid.txt")) return;
            string folder = Path.GetDirectoryName(report.summary.outputPath);
            File.Copy("steam_appid.txt", Path.Combine(folder, "steam_appid.txt"), true);
        }
    }
}
