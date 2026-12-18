using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// A safety net for the bug where none of the 3D models showed up in the Android build.
///
/// Every model and greybox shape is drawn with the URP "Lit" shader, and its "ForwardLit"
/// pass is the one that draws the object's colour. While building, URP removes ("strips")
/// the shader variants the project's URP assets don't need. When the build used the wrong
/// URP asset, URP stripped ALL ForwardLit variants (the log said "After scriptable
/// stripping: 0"), so on the phone every model had nothing to draw with and was invisible.
///
/// This runs after URP's stripping (highest callbackOrder = called last), counts the
/// ForwardLit variants that are left, and fails the build with a clear message if there
/// are none, instead of shipping an app with invisible models.
/// </summary>
public class PixieShaderCheck : IPreprocessShaders, IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    private const string LitShader = "Universal Render Pipeline/Lit";
    private const string DrawPass = "ForwardLit";

    private static bool sawLit;
    private static int forwardLitVariants;

    /// <summary>ForwardLit variants left in the last build (for the build menu's summary).</summary>
    public static int LastForwardLitVariants => forwardLitVariants;
    public static bool LastBuildHadLit => sawLit;

    public int callbackOrder => int.MaxValue; // after URP has stripped

    public void OnPreprocessBuild(BuildReport report)
    {
        sawLit = false;
        forwardLitVariants = 0;
    }

    public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
    {
        if (shader == null || shader.name != LitShader) return;
        sawLit = true;
        if (snippet.passName == DrawPass) forwardLitVariants += data.Count;
    }

    public void OnPostprocessBuild(BuildReport report)
    {
        if (!sawLit) return; // nothing used the Lit shader (or the shaders came from the cache untouched)
        if (forwardLitVariants > 0)
        {
            Debug.Log($"Pixie Pantry: shader check OK, {forwardLitVariants} \"{DrawPass}\" variants of {LitShader} in the {report.summary.platform} build.");
            return;
        }
        throw new BuildFailedException(
            $"Pixie Pantry: every \"{DrawPass}\" variant of {LitShader} was stripped from the {report.summary.platform} build, " +
            "so all 3D models would be invisible. Switch the Editor to this platform first (File > Build Profiles > Switch Platform, " +
            "or use the Pixie Pantry > Build menu, which does it for you) and check Project Settings > Quality: the platform must " +
            "use a URP asset from Assets/Settings.");
    }
}
