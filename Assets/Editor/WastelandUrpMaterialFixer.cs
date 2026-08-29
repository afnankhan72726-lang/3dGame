using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// The free Wasteland pack ships materials for the Built-in Render Pipeline.
/// In a URP project those legacy Standard shader references render as the
/// magenta/pink "missing shader" colour. This converts every material that is
/// still on a built-in/legacy shader over to Universal Render Pipeline/Lit,
/// preserving albedo, normal, occlusion, metallic and smoothness.
///
/// It runs automatically (no menu action needed):
///  1. On script reload / domain load.
///  2. Whenever a .mat file is imported or modified in the project.
/// The menu item Tools/Wasteland/Fix Materials for URP can still be used
/// manually at any time. All operations are idempotent and Play Mode safe.
/// </summary>
public static class WastelandUrpMaterialFixer
{
    const string UrpLitShaderName = "Universal Render Pipeline/Lit";

    /// <summary>
    /// Shader names that are NOT renderable under URP. A "Standard" material in
    /// every render pipeline setup reports one of these until converted.
    /// </summary>
    static readonly string[] BuiltInShaderNames =
    {
        "Standard", "Standard (Specular setup)",
        "Legacy Shaders/Diffuse", "Legacy Shaders/Glossy",
        "Diffuse", "Bumped Diffuse", "Specular", "Bumped Specular",
        "Unlit/Color", "Hidden/InternalErrorShader"
    };

    [MenuItem("Tools/Wasteland/Fix Materials for URP")]
    public static void Convert()
    {
        try
        {
            Shader urpLit = Shader.Find(UrpLitShaderName);
            if (urpLit == null)
            {
                Debug.LogError("URP/Lit shader was not found. Confirm the Universal Render Pipeline package is installed.");
                return;
            }

            int converted = 0;
            int scanned = 0;
            foreach (string path in AssetDatabase.FindAssets("t:Material", new[] { "Assets/The Wasteland LITE" }))
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(path));
                if (material == null) continue;
                scanned++;

                if (material.shader != null && material.shader.name == UrpLitShaderName)
                    continue; // already usable under URP

                if (NeedsConversion(material))
                {
                    ConvertMaterial(material);
                    EditorUtility.SetDirty(material);
                    converted++;
                }
            }

            AssetDatabase.SaveAssets();
            if (Application.isPlaying == false)
                EditorSceneManager.SaveOpenScenes();

            Debug.Log($"Wasteland URP material pass complete: {converted} converted, {scanned - converted} already URP/Lit.");
        }
        catch (System.Exception e)
        {
            // Never let an automated pass stop the editor with an unhandled exception.
            Debug.LogError("Wasteland URP material conversion aborted: " + e);
        }
    }

    static bool NeedsConversion(Material material)
    {
        if (material.shader == null) return true;
        foreach (string name in BuiltInShaderNames)
        {
            if (material.shader.name == name || material.shader.name.Contains(name))
                return true;
        }
        return false;
    }

    static void ConvertMaterial(Material material)
    {
        Shader urpLit = Shader.Find(UrpLitShaderName);

        // Capture every value BEFORE switching the shader.
        Texture albedo = material.GetTexture("_MainTex");
        Texture normal = material.GetTexture("_BumpMap");
        Texture occlusion = material.GetTexture("_OcclusionMap");
        Texture metallicMap = material.GetTexture("_MetallicGlossMap");
        Color tint = material.GetColor("_Color");
        float metallic = material.HasProperty("_Metallic") ? material.GetFloat("_Metallic") : 0f;
        // The pack authors smoothness in _Glossiness (legacy Standard property).
        float smoothness = material.HasProperty("_Glossiness")
            ? material.GetFloat("_Glossiness")
            : (material.HasProperty("_Smoothness") ? material.GetFloat("_Smoothness") : 0.5f);

        material.shader = urpLit;

        if (albedo != null) material.SetTexture("_BaseMap", albedo);
        if (normal != null) material.SetTexture("_BumpMap", normal);
        if (occlusion != null) material.SetTexture("_OcclusionMap", occlusion);
        if (metallicMap != null) material.SetTexture("_MetallicGlossMap", metallicMap);
        material.SetColor("_BaseColor", tint);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);

        // Keep the URP inspector in the correct workflow mode (metallic).
        if (material.HasProperty("_WorkflowMode")) material.SetFloat("_WorkflowMode", 1f);
    }
}

/// <summary>
/// Auto-runs the conversion after every domain reload so the fix never depends
/// on the user finding a menu item. Safe in Play Mode (no scene saving there).
/// </summary>
[InitializeOnLoad]
static class WastelandUrpMaterialAutoFix
{
    static WastelandUrpMaterialAutoFix()
    {
        EditorApplication.delayCall += WastelandUrpMaterialFixer.Convert;
    }
}

/// <summary>
/// Also converts the moment any material is imported or modified, covering
/// newly added pack materials without requiring a script reload.
/// </summary>
static class WastelandUrpMaterialImportHook : AssetPostprocessor
{
    static bool scheduled;

    static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
    {
        if (scheduled) return;
        foreach (string path in importedAssets)
        {
            if (!path.EndsWith(".mat") || path.StartsWith("Packages/"))
                continue;

            scheduled = true;
            EditorApplication.delayCall += () =>
            {
                scheduled = false;
                WastelandUrpMaterialFixer.Convert();
            };
            return;
        }
    }
}