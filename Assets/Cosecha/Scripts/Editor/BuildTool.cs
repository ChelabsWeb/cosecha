// Compilación del juego para Windows: -executeMethod Cosecha.EditorTools.BuildTool.Windows
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Cosecha.EditorTools
{
    public static class BuildTool
    {
        // -buildOut Build/Prueba/Cosecha.exe compila a otra carpeta (para probar sin cerrar el juego abierto).
        static string OutArg()
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-buildOut") return a[i + 1];
            return null;
        }

        [MenuItem("Cosecha/Compilar para Windows")]
        public static void Windows()
        {
            PlayerSettings.productName = "Cosecha";
            PlayerSettings.companyName = "Chelabs";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080;
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { SceneBuilder.ScenePath },
                locationPathName = OutArg() ?? "Build/Windows/Cosecha.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var r = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[Cosecha] Build {r.summary.result} · {r.summary.totalSize / (1024 * 1024)} MB · {r.summary.totalErrors} errores");
            if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
