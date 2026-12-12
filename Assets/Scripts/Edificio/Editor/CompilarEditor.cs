using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Menú para generar el ejecutable de Windows sin pasar por la ventana de Build Profiles.
// Deja el juego en Builds/Windows/ (carpeta ignorada por Git).
public static class CompilarEditor
{
    const string ESCENA = "Assets/Scenes/Escenario.unity";

    [MenuItem("FICCT/Compilar ejecutable Windows")]
    static void CompilarWindows()
    {
        PlayerSettings.productName = "Simulacro de incendio FICCT";
        PlayerSettings.companyName = "FICCT UAGRM";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.runInBackground = true;
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ESCENA, true) };

        string carpeta = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Windows"));
        Directory.CreateDirectory(carpeta);
        BuildPlayerOptions opciones = new BuildPlayerOptions
        {
            scenes = new[] { ESCENA },
            locationPathName = Path.Combine(carpeta, "SimulacroFICCT.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        BuildReport r = BuildPipeline.BuildPlayer(opciones);
        BuildSummary s = r.summary;
        Debug.Log($"BUILD {s.result}: {s.outputPath} | {s.totalSize / (1024 * 1024)} MB | {s.totalTime.TotalSeconds:0} s | errores {s.totalErrors}");
    }
}
