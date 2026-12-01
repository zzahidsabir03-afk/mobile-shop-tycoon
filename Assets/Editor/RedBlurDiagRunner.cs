// RedBlurDiagRunner — Editor launcher for RedBlurDiag.
// Opens ShopScene, enters Play mode, then adds the RedBlurDiag
// MonoBehaviour to a new GameObject IN PLAY MODE (via
// playModeStateChanged). A GameObject created in edit mode is DESTROYED
// by the scene reload when Play mode starts, which is why the first
// version never dumped anything. The MonoBehaviour dumps the live scene,
// screenshots, and quits the Editor itself. The scene is NEVER saved
// with the diagnostic object in it. Run WITHOUT -batchmode and WITHOUT
// -quit (GUI Editor on Xvfb).
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RedBlurDiagRunner
{
    public static void Run()
    {
        Debug.Log("[RedBlurDiagRunner] started " + System.DateTime.Now);
        EditorSceneManager.OpenScene("Assets/Scenes/ShopScene.unity");
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        Debug.Log("[RedBlurDiagRunner] entering play mode");
        EditorApplication.EnterPlaymode();
    }

    static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode) return;
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        var go = new GameObject("RedBlurDiag");
        go.AddComponent<RedBlurDiag>();
        Debug.Log("[RedBlurDiagRunner] diagnostic attached in play mode");
    }
}
