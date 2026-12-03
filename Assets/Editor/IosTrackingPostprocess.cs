using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Project.EditorTools
{
    public class IosTrackingPostprocess : IPostprocessBuildWithReport
    {
        const string Usage =
            "Mine Attack uses this identifier to show ads. You can play the game if you decline.";

        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.iOS)
                return;

            string plistPath = Path.Combine(report.summary.outputPath, "Info.plist");
            if (!File.Exists(plistPath))
                return;

            string text = File.ReadAllText(plistPath);
            if (text.Contains("NSUserTrackingUsageDescription"))
                return;

            const string entry =
                "\t<key>NSUserTrackingUsageDescription</key>\n\t<string>" + Usage + "</string>\n";
            text = text.Replace("</dict>\n</plist>", entry + "</dict>\n</plist>");
            File.WriteAllText(plistPath, text);
        }
    }
}
