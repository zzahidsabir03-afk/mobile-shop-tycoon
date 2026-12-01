using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;

public static class FixPerSpriteMaterial
{
    public static void Fix()
    {
        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>("Packages/com.unity.render-pipelines.universal/Shaders/2D/Sprite-Unlit-Default.shader");
        if (shader == null)
        {
            Debug.LogError("PERSPRITE: shader NOT found");
            return;
        }
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/ShopScene.unity");
        int n = 0;
        foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            // One material instance per renderer: sharing one material makes
            // the batcher sample a single texture for every sprite.
            var mat = new Material(shader);
            mat.name = "SpriteMat_" + sr.gameObject.name;
            sr.sharedMaterial = mat;
            n++;
            Debug.Log("PERSPRITE: " + sr.gameObject.name + " sprite=" + (sr.sprite != null ? sr.sprite.name : "NULL") + " tex=" + (sr.sprite != null && sr.sprite.texture != null ? sr.sprite.texture.name : "NULL"));
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("PERSPRITE: assigned unique materials to " + n + " SpriteRenderers");
    }
}
