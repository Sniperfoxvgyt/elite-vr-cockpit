using UnityEditor;
using UnityEditor.Build.Reporting;

/// <summary>
/// Batchmode entry points for the EditPanel port.
/// Run with: Unity.exe -batchmode -nographics -projectPath <proj> -executeMethod PortBuild.BuildWin64 -quit
/// </summary>
public static class PortBuild
{
    public static void BuildWin64()
    {
        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/EVRC.unity" },
            locationPathName = "E:/AI/VR hotas/EliteVRCockpit-ported/Elite VR Cockpit.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Build failed: " + report.summary.result);
        UnityEngine.Debug.Log("PORT BUILD SUCCEEDED: " + options.locationPathName);
    }
}
