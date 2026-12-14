using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildWindows
{
    [MenuItem("Build/Compilar Windows (x64)")]
    public static void Compilar()
    {
        const string cena = "Assets/Scenes/SampleScene.unity";
        string pasta = Path.Combine("Builds", "Windows");
        Directory.CreateDirectory(pasta);

        BuildPlayerOptions opcoes = new BuildPlayerOptions
        {
            scenes = new[] { cena },
            locationPathName = Path.Combine(pasta, "OsPatosDaUnifei.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };

        BuildReport relatorio = BuildPipeline.BuildPlayer(opcoes);

        if (relatorio.summary.result == BuildResult.Succeeded)
            Debug.Log($"Build concluído em {opcoes.locationPathName}");
        else
            Debug.LogError($"Build falhou: {relatorio.summary.result}");
    }
}