using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Sheru.EditorTools
{
    /// <summary>
    /// One-click Android builds.
    ///   Sheru Bhai > Build Android APK (test)          -> Builds/Android/*.apk  (install on a phone)
    ///   Sheru Bhai > Build Android AAB (Google Play)   -> Builds/Android/*.aab  (upload to Play Console)
    ///
    /// Command line / CI (no editor UI):
    ///   Unity -batchmode -quit -projectPath . -executeMethod Sheru.EditorTools.SheruBuild.BuildAabCli -logFile build.log
    /// Signing for CI via environment variables:
    ///   SHERU_KEYSTORE (path), SHERU_KEYSTORE_PASS, SHERU_KEY_ALIAS, SHERU_KEY_PASS
    /// </summary>
    public static class SheruBuild
    {
        [MenuItem("Sheru Bhai/Build Android APK (test)", priority = 20)]
        public static void BuildApk() => Build(false, false);

        [MenuItem("Sheru Bhai/Build Android AAB (Google Play)", priority = 21)]
        public static void BuildAab() => Build(true, false);

        [MenuItem("Sheru Bhai/Increase Version Code", priority = 22)]
        public static void BumpVersionCode()
        {
            PlayerSettings.Android.bundleVersionCode++;
            Debug.Log("[Sheru] versionCode = " + PlayerSettings.Android.bundleVersionCode);
        }

        public static void BuildApkCli() => Build(false, true);
        public static void BuildAabCli() => Build(true, true);

        /// <summary>
        /// Entry point for GitHub Actions (game-ci/unity-builder buildMethod). Reads the builder's arguments:
        /// -customBuildPath, -androidExportType, -androidVersionCode, -androidKeystoreName/Pass, -androidKeyaliasName/Pass.
        /// </summary>
        public static void BuildCi()
        {
            string Arg(string name)
            {
                var args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length - 1; i++)
                    if (args[i] == "-" + name && !args[i + 1].StartsWith("-")) return args[i + 1];
                return null;
            }
            bool aab = Arg("androidExportType") == "androidAppBundle";
            if (int.TryParse(Arg("androidVersionCode"), out int code) && code > 0) PlayerSettings.Android.bundleVersionCode = code;
            string ks = Arg("androidKeystoreName");
            if (!string.IsNullOrEmpty(ks) && File.Exists(ks))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = Path.GetFullPath(ks);
                PlayerSettings.Android.keystorePass = Arg("androidKeystorePass");
                PlayerSettings.Android.keyaliasName = Arg("androidKeyaliasName");
                PlayerSettings.Android.keyaliasPass = Arg("androidKeyaliasPass");
            }
            Build(aab, true, Arg("customBuildPath"));
        }

        static void Build(bool aab, bool cli, string outputPath = null)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            if (!EditorBuildSettings.scenes.Any(s => s.enabled)) SheruSetup.Setup();

            ApplySigningFromEnvironment();
            if (aab && !PlayerSettings.Android.useCustomKeystore)
            {
                const string msg = "Google Play rejects bundles signed with the debug key.\n" +
                                   "Set your upload keystore in Project Settings > Player > Android > Publishing Settings " +
                                   "(or SHERU_KEYSTORE env vars) and build again.";
                if (cli) { Debug.LogError(msg); EditorApplication.Exit(2); return; }
                if (!EditorUtility.DisplayDialog("Upload key missing", msg, "Build anyway (testing)", "Cancel")) return;
            }

            EditorUserBuildSettings.buildAppBundle = aab;

            string ver = PlayerSettings.bundleVersion + "-" + PlayerSettings.Android.bundleVersionCode;
            Directory.CreateDirectory("Builds/Android");
            string path = $"Builds/Android/SheruBhaiRunner-{ver}.{(aab ? "aab" : "apk")}";
            if (!string.IsNullOrEmpty(outputPath))
            {
                path = Path.ChangeExtension(outputPath, aab ? "aab" : "apk");
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            }

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[Sheru] Build {s.result}: {path}  ({s.totalSize / (1024f * 1024f):0.0} MB, {s.totalTime})");
            if (cli) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
            else if (s.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(path);
        }

        static void ApplySigningFromEnvironment()
        {
            // CI: version code from the pipeline (e.g. GitHub run number) so every build can be installed over the last one
            if (int.TryParse(Environment.GetEnvironmentVariable("SHERU_VERSION_CODE"), out int code) && code > 0)
                PlayerSettings.Android.bundleVersionCode = code;

            string ks = Environment.GetEnvironmentVariable("SHERU_KEYSTORE");
            if (string.IsNullOrEmpty(ks)) return;
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = ks;
            PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("SHERU_KEYSTORE_PASS");
            PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("SHERU_KEY_ALIAS");
            PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("SHERU_KEY_PASS");
        }
    }
}
