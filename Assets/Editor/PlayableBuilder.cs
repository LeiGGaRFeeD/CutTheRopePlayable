using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Builds a size-optimized WebGL playable: Brotli compression with a JS
// decompression fallback (so it runs on any static host, even without
// Content-Encoding headers) and a clean full-screen index.html.
// Run from the menu or:
//   Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod PlayableBuilder.Build
public static class PlayableBuilder
{
    const string BuildDir = "Builds/WebGL";

    [MenuItem("Build/WebGL Playable")]
    public static void Build()
    {
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
        PlayerSettings.WebGL.decompressionFallback = true; // works from dumb static hosts
        PlayerSettings.WebGL.dataCaching = false;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;
        PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
        PlayerSettings.stripEngineCode = true;
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.runInBackground = true;

        var report = BuildPipeline.BuildPlayer(
            new[] { ScenePath() },
            BuildDir, BuildTarget.WebGL, BuildOptions.None);

        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("Build failed: " + report.summary.result);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            return;
        }

        WriteIndex();

        long total = 0;
        foreach (var f in Directory.GetFiles(Path.Combine(BuildDir, "Build")))
            total += new FileInfo(f).Length;
        Debug.Log($"Playable built at {BuildDir} — transferred size ~{total / (1024f * 1024f):F1} MB. " +
                  "Launch with run.command (or serve the folder over http).");
    }

    static string ScenePath()
    {
        foreach (var scene in EditorBuildSettings.scenes)
        {
            if (!scene.enabled) continue;
            string path = AssetDatabase.GUIDToAssetPath(scene.guid);
            if (!string.IsNullOrEmpty(path)) return path;
        }
        var guids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" });
        if (guids.Length == 0) throw new InvalidOperationException("No scenes found");
        return AssetDatabase.GUIDToAssetPath(guids[0]);
    }

    static void WriteIndex()
    {
        string name = new DirectoryInfo(BuildDir).Name; // unity names files after the folder
        string suffix;
        if (PlayerSettings.WebGL.compressionFormat == WebGLCompressionFormat.Disabled)
            suffix = "";
        else if (PlayerSettings.WebGL.decompressionFallback)
            suffix = ".unityweb";
        else
            suffix = PlayerSettings.WebGL.compressionFormat == WebGLCompressionFormat.Brotli ? ".br" : ".gz";

        string html = Template.Replace("__NAME__", name).Replace("__SUFFIX__", suffix);
        File.WriteAllText(Path.Combine(BuildDir, "index.html"), html);
    }

    const string Template = @"<!DOCTYPE html>
<html lang=""en"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no, viewport-fit=cover"">
<title>Road Rush</title>
<style>
  html, body { margin: 0; padding: 0; width: 100%; height: 100%; overflow: hidden; background: #10131c;
               display: flex; align-items: center; justify-content: center; }
  /* portrait (9:16) container centered in whatever frame the host gives us;
     the canvas fills it, so Unity renders phone-shaped everywhere */
  #wrap { position: relative; height: 100%; aspect-ratio: 9 / 16; max-width: 100%; }
  #game { width: 100%; height: 100%; display: block; touch-action: none; background: #2b4d28; }
  #bar { position: absolute; left: 50%; top: 55%; width: 40%; max-width: 260px; height: 10px;
         transform: translate(-50%, -50%); background: rgba(255,255,255,.15); border-radius: 6px; overflow: hidden; }
  #fill { width: 0; height: 100%; background: #5cb62f; transition: width .1s; }
</style>
</head>
<body>
<div id=""wrap"">
<canvas id=""game""></canvas>
<div id=""bar""><div id=""fill""></div></div>
</div>
<script src=""Build/__NAME__.loader.js""></script>
<script>
  var bar = document.getElementById(""bar""), fill = document.getElementById(""fill"");
  createUnityInstance(document.getElementById(""game""), {
    dataUrl: ""Build/__NAME__.data__SUFFIX__"",
    frameworkUrl: ""Build/__NAME__.framework.js__SUFFIX__"",
    codeUrl: ""Build/__NAME__.wasm__SUFFIX__"",
    companyName: ""Portfolio"",
    productName: ""RoadRush"",
    productVersion: ""1.0"",
    devicePixelRatio: Math.min(window.devicePixelRatio || 1, 2)
  }, function (p) { fill.style.width = (100 * p) + ""%""; })
   .then(function () { bar.style.display = ""none""; })
   .catch(function (e) { console.error(e); });
</script>
</body>
</html>
";
}
