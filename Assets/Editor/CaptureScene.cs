using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor.SceneManagement;
using System.IO;

public static class CaptureScene
{
    public static void Capture()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/ShopScene.unity");
        var cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("CaptureCamera");
            cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5;
            cam.transform.position = new Vector3(0, 0, -10);
            cam.backgroundColor = new Color(0.12f, 0.14f, 0.18f);
            cam.clearFlags = CameraClearFlags.SolidColor;
        }
        int w = 1280, h = 720;
        // In batchmode Screen.width/height are 0, so a CanvasScaler in
        // Scale-With-Screen-Size mode scales the whole HUD to zero and it
        // vanishes from the capture. Force constant pixels for this render
        // only (the game itself keeps its resolution scaling).
        var canvas = Object.FindObjectOfType<Canvas>();
        UnityEngine.UI.CanvasScaler scaler = null;
        CanvasScaler.ScaleMode oldMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        if (canvas != null)
        {
            scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            if (scaler != null)
            {
                oldMode = scaler.uiScaleMode;
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                scaler.scaleFactor = 1f;
            }
            Debug.Log("CAPTURE canvas mode=" + canvas.renderMode + " camera=" +
                (canvas.worldCamera != null ? canvas.worldCamera.name : "NULL") +
                " Screen=" + Screen.width + "x" + Screen.height);
            Canvas.ForceUpdateCanvases();
        }
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        if (scaler != null) scaler.uiScaleMode = oldMode;
        File.WriteAllBytes("/tmp/unity-shop-scene.png", tex.EncodeToPNG());
        Debug.Log("SCREENSHOT_SAVED /tmp/unity-shop-scene.png");
    }
}
