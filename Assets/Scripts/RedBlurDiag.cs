// RedBlurDiag — Play-mode scene dump to find the red fill.
// Runs from the PLAYER Update loop (MonoBehaviour), because
// EditorApplication.update does not fire in Play mode in this headless
// Editor (proven by the Phase1VerifyRunner). Dumps every GameObject with
// its SpriteRenderer / UI Image / Camera details to
// ~/workspace/mobile-shop-game/verify/redblur-dump.txt, screenshots the
// Game view, then quits the Editor. The object is added at runtime by
// RedBlurDiagRunner and the scene is NEVER saved with it in.
using UnityEngine;
using UnityEngine.UI;
using System.IO;
using System.Text;

public class RedBlurDiag : MonoBehaviour
{
    float _t0;
    bool _done;

    void Start()
    {
        _t0 = Time.time;
    }

    void Update()
    {
        if (_done) return;
        if (Time.time - _t0 < 4f) return;
        _done = true;
        var sb = new StringBuilder();
        sb.AppendLine("RED BLUR DUMP " + System.DateTime.Now + " playTime=" + Time.time);
        sb.AppendLine("== Cameras ==");
        foreach (var cam in Camera.allCameras)
        {
            sb.AppendLine($"CAM {cam.name} bg={cam.backgroundColor} clearFlags={cam.clearFlags} orthoSize={cam.orthographicSize} pos={cam.transform.position} near={cam.nearClipPlane} far={cam.farClipPlane} cullingMask={cam.cullingMask}");
        }
        sb.AppendLine("== All GameObjects ==");
        foreach (var go in FindObjectsOfType<GameObject>())
        {
            if (go.transform.parent != null && go.transform.parent.name == "LabelShadow") continue;
            var sr = go.GetComponent<SpriteRenderer>();
            var img = go.GetComponent<Image>();
            var tm = go.GetComponent<TextMesh>();
            var txt = go.GetComponent<Text>();
            var mr = go.GetComponent<MeshRenderer>();
            string extra = "";
            if (sr != null)
            {
                string mat = sr.sharedMaterial != null ? (sr.sharedMaterial.shader != null ? sr.sharedMaterial.shader.name : "shader null") : "mat null";
                string tex = sr.sprite != null ? sr.sprite.texture.name + " " + sr.sprite.texture.width + "x" + sr.sprite.texture.height : "sprite null";
                extra += $" [SR sprite={tex} color={sr.color} order={sr.sortingOrder} mat={mat}]";
            }
            if (img != null) extra += $" [Image color={img.color} sprite={(img.sprite != null ? img.sprite.name : "null")}]";
            if (tm != null) extra += $" [TextMesh '{tm.text}' color={tm.color}]";
            if (txt != null) extra += $" [Text '{txt.text}' color={txt.color}]";
            if (mr != null) extra += $" [MeshRenderer mat={(mr.sharedMaterial != null ? mr.sharedMaterial.shader.name : "null")}]";
            sb.AppendLine($"{(go.activeInHierarchy ? "A" : "x")} {go.name} pos={go.transform.position} scale={go.transform.lossyScale}{extra}");
        }
        string path = System.Environment.GetEnvironmentVariable("HOME") + "/workspace/mobile-shop-game/verify/redblur-dump.txt";
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, sb.ToString());
        Debug.Log("[RedBlurDiag] dump written to " + path);
        string shot = System.Environment.GetEnvironmentVariable("HOME") + "/workspace/mobile-shop-game/verify/redblur-shot.png";
        ScreenCapture.CaptureScreenshot(shot);
        Debug.Log("[RedBlurDiag] screenshot " + shot);
        Invoke(nameof(Quit), 1f);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
        UnityEditor.EditorApplication.Exit(0);
#endif
    }
}
