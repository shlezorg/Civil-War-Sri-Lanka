using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace EchoesNorth.EditorTools
{
    /// <summary>Checks the content, copies what the game needs and makes the Windows build.</summary>
    public static class WindowsBuild
    {
        private const string Streaming = "Assets/StreamingAssets";
        public const string Output = "Builds/Windows/EchoesOfTheNorth.exe", SecondOutput = "Builds/Windows-new/EchoesOfTheNorth.exe";

        [MenuItem("Echoes/Build for Windows")]
        public static void Build()
        {
            var repo = Path.GetFullPath("..");
            CheckContent(repo);
            var output = InUse(Output) ? SecondOutput : Output;
            try
            {
                Copy(repo, "localization");
                Copy(repo, "prototype");
                AssetDatabase.Refresh();
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
                var report = BuildPipeline.BuildPlayer(Array.ConvertAll(EditorBuildSettings.scenes, s => s.path), output, BuildTarget.StandaloneWindows64, BuildOptions.None);
                if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("The Windows build failed. See the log above.");
                UnityEngine.Debug.Log($"Windows build finished: {output}, {report.summary.totalSize / 1048576} MB");
            }
            finally
            {
                AssetDatabase.DeleteAsset(Streaming);
            }
        }

        /// <summary>True while somebody plays the last build. Windows does not let us replace it then.</summary>
        private static bool InUse(string file)
        {
            if (!File.Exists(file)) return false;
            try
            {
                using var _ = File.Open(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                return false;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return true;
            }
        }

        private static void CheckContent(string repo)
        {
            using var check = Process.Start(new ProcessStartInfo("python", "tools/content.py check")
                { WorkingDirectory = repo, UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true })!;
            var output = check.StandardOutput.ReadToEnd();
            check.WaitForExit();
            if (check.ExitCode != 0) throw new BuildFailedException("The content check failed:\n" + output);
        }

        private static void Copy(string repo, string folder)
        {
            var target = Path.Combine(Streaming, "content", folder);
            Directory.CreateDirectory(target);
            foreach (var file in Directory.GetFiles(Path.Combine(repo, "content", folder), "*.json"))
                File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
        }
    }
}
