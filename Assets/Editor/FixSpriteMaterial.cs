using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;

public static class FixSpriteMaterial
{
    public static void Fix()
    {
        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>("Packages/com.unity.render-pipelines.universal/Shaders/2D/Sprite-Unlit-Default.shader");
        if (shader == null)
        {
            Debug.LogError("FIX: URP Sprite-Unlit shader NOT found via AssetDatabase");
            return;
        }
        Debug.Log("FIX: shader found: " + shader.name);
        const string matPath = "Assets/Art/SpriteUnlit.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
            Debug.Log("FIX: created " + matPath);
        }
        else
        {
            mat.shader = shader;
            Debug.Log("FIX: reusing " + matPath);
        }
        AssetDatabase.SaveAssets();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/ShopScene.unity");
        int n = 0;
        foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            sr.sharedMaterial = mat;
            n++;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("FIX: assigned material to " + n + " SpriteRenderers, scene saved");
    }
}
