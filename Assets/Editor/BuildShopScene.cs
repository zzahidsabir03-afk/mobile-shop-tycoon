using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Builds Assets/Scenes/ShopScene.unity from scratch (Chapter 1, Scenes 1.1+1.2):
/// ONE rich illustration as the whole shop (shop-bg5, 2048x1152, in
/// storyboard scene 1-1's style): glass door LEFT, video wall with a
/// generic phone + neat pegboard on the back wall, TWO glass display
/// cases in the middle floor STOCKED with phones, low modest counter on
/// the RIGHT with the shopkeeper baked in behind it (navy polo,
/// clean-shaven), tree in a white planter by the door, bright even
/// white light, no boxes. The user rejected both assembled-sprite
/// renders ("bakwaas") and likes storyboard 1-1, so the background is
/// now a single cohesive illustration; only the customer sprite stays
/// separate (it walks in and gets served), plus the HUD. Run via:
///   Unity -batchmode -executeMethod BuildShopScene.Build -quit -projectPath ...
/// </summary>
public static class BuildShopScene
{
    const string ArtDir = "Assets/Art";
    static Font _arial;
    // One material instance per SpriteRenderer. A single shared material
    // makes the batcher sample one texture for every sprite (all sprites
    // render as the same image). Never share a sprite material.
    static Shader _spriteShader;

    static Material NewSpriteMaterial()
    {
        return new Material(_spriteShader);
    }

    public static void Build()
    {
        Debug.Log("BUILD_SHOP_SCENE start");
        _arial = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        CreateCoinAndWhiteTextures();
        AssetDatabase.Refresh();
        foreach (string f in Directory.GetFiles(ArtDir, "*.png"))
            SetSpriteImport("Assets/Art/" + Path.GetFileName(f));
        // shop-bg5 is the whole shop; its WebGL-compressed form renders as a
        // red blur in the player (verified in the cloud browser and locally),
        // so force it uncompressed (RGBA32) on WebGL. The Editor capture is
        // unaffected (it uses the raw texture either way).
        SetWebGLUncompressed("Assets/Art/shop-bg5.png");
        AssetDatabase.Refresh();

        _spriteShader = GetSpriteShader();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------- Camera ----------
        var camGo = new GameObject("MainCamera");
        var cam = camGo.AddComponent<Camera>();
        camGo.tag = "MainCamera";
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.98f, 0.94f, 0.86f);
        camGo.AddComponent<AudioListener>();

        // Global 2D light (belt and braces for lit sprites).
        var lightGo = new GameObject("GlobalLight");
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;
        light.intensity = 1f;

        // ---------- Background ----------
        // ONE illustration is the whole shop (2048x1152 at PPU 100 ->
        // 20.48 x 11.52 units; scale 0.868 fits 17.78 x 10). The shop,
        // counter, glass cases, video wall, tree and the SHOPKEEPER are
        // all baked into this image, so there are no separate
        // table/case/counter/shopkeeper sprites any more (the assembled
        // look was what the user rejected). Only the customer stays a
        // separate sprite. World mapping, verified by pixel scan:
        // world_x = (px-1024)/100*0.868, world_y = (576-py)/100*0.868.
        // Door frame right edge px 560 (door centre px 280 -> x -6.5);
        // glass cases px 790-1500 (centre px 1145 -> x 1.0); counter
        // top py 744-793, left end px 1530 (-> x 4.4); shopkeeper head
        // px 1795, py 520 (-> x 6.7, y 0.5).
        var bgGo = new GameObject("Background");
        var bgSr = bgGo.AddComponent<SpriteRenderer>();
        bgSr.sprite = LoadSprite("Assets/Art/shop-bg5.png");
        bgSr.sortingOrder = 0;
        bgSr.sharedMaterial = NewSpriteMaterial();
        bgGo.transform.localScale = Vector3.one * 0.868f;

        // No CounterFront strip, no Shopkeeper, no GlassDisplayCase and
        // no OpenTable objects any more: all of them are baked into
        // shop-bg5.png. Keeping them would double everything on screen.

        // No shelf items on the counter any more (user rule: counter stays
        // bare). Stock still lives in GameState; the manager's shelf arrays
        // are empty so UpdateShelfCounts() is a harmless no-op.
        var shelfObjects = new GameObject[0];
        var shelfLabels = new TextMesh[0];

        // ---------- Place markers ----------
        // Measured from shop-bg5.png by pixel scan (see the background
        // comment). Door is on the LEFT; the floor in front of it stays
        // clear. Customers browse at the glass cases, then wait at the
        // counter. CounterPos (5.5) puts the customer in front of the
        // counter's left end, left of the baked shopkeeper (x 6.7), so
        // the customer never covers him. RegisterPos sits on the counter
        // top surface in front of the shopkeeper. The speech bubble
        // (world y -2.77) clears the baked shopkeeper: his head is at
        // y ~0.5 and his visible body ends at the counter top (~y -1.5).
        var doorPos = Marker("DoorPos", -6.5f, -4.3f);
        var shelfPos = Marker("ShelfPos", 1.0f, -4.3f);
        var counterPos = Marker("CounterPos", 5.5f, -4.3f);
        var registerPos = Marker("RegisterPos", 6.6f, -1.6f);

        // ---------- Posed customer for the screenshot (removed at runtime) ----------
        var poseGo = new GameObject("PoseCustomer");
        var poseSr = poseGo.AddComponent<SpriteRenderer>();
        poseSr.sprite = LoadSprite("Assets/Art/customer-student.png");
        poseSr.sortingOrder = 4;
        poseSr.sharedMaterial = NewSpriteMaterial();
        poseGo.transform.position = counterPos.transform.position;
        poseGo.transform.localScale = Vector3.one * 0.34f;
        AddBubble(poseGo, "I need a fast charger!", 5);

        // ---------- ShopManager ----------
        var mgrGo = new GameObject("ShopManager");
        var mgr = mgrGo.AddComponent<ShopManager>();
        mgr.CustomerStudentSprite = LoadSprite("Assets/Art/customer-student.png");
        mgr.CustomerUncleSprite = LoadSprite("Assets/Art/customer-uncle.png");
        mgr.CoinSprite = LoadSprite("Assets/Art/coin.png");
        // Shelf accessory sprites (were never assigned: all four were
        // fileID 0 in the scene, so the shelf items rendered invisible and
        // ShopManager logged "shelf sprite missing" for each).
        mgr.ItemChargerSprite = LoadSprite("Assets/Art/item-charger2.png");
        mgr.ItemCableSprite = LoadSprite("Assets/Art/item-cable2.png");
        mgr.ItemCaseSprite = LoadSprite("Assets/Art/item-case2.png");
        mgr.ItemEarbudsSprite = LoadSprite("Assets/Art/item-earbuds2.png");
        mgr.DoorPos = doorPos.transform;
        mgr.ShelfPos = shelfPos.transform;
        mgr.CounterPos = counterPos.transform;
        mgr.RegisterPos = registerPos.transform;
        mgr.ShelfItemObjects = shelfObjects;
        mgr.ShelfCountLabels = shelfLabels;

        // ---------- HUD Canvas (Screen Space - Camera so batch capture sees it) ----------
        var canvasGo = new GameObject("HUDCanvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5f;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        canvasGo.AddComponent<GraphicRaycaster>();

        var eventGo = new GameObject("EventSystem");
        eventGo.AddComponent<EventSystem>();
        eventGo.AddComponent<StandaloneInputModule>();

        // Top bar.
        var bar = MakeImage(canvasGo.transform, "TopBar", new Color(0.05f, 0.35f, 0.35f, 0.92f),
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -32f), new Vector2(0f, 64f));

        mgr.DayText = MakeText(bar.transform, "DayText", "Day 1", 26, Color.white,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(90f, 0f), new Vector2(140f, 40f), TextAnchor.MiddleLeft);
        mgr.CashText = MakeText(bar.transform, "CashText", "$250.00", 30, new Color(1f, 0.85f, 0.3f),
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(290f, 0f), new Vector2(180f, 40f), TextAnchor.MiddleLeft);
        mgr.LevelText = MakeText(bar.transform, "LevelText", "L1", 26, Color.white,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(500f, 0f), new Vector2(70f, 40f), TextAnchor.MiddleLeft);

        // Progress bar (bg + green fill).
        var progBg = MakeImage(bar.transform, "ProgressBg", new Color(0f, 0f, 0f, 0.5f),
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(700f, 0f), new Vector2(260f, 22f));
        var fill = MakeImage(progBg.transform, "ProgressFill", new Color(0.2f, 0.8f, 0.3f),
            new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.fillAmount = 0.28f;
        mgr.ProgressFill = fill;

        mgr.GoalText = MakeText(bar.transform, "GoalText", "Goal $900", 24, Color.white,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(900f, 0f), new Vector2(160f, 40f), TextAnchor.MiddleLeft);

        // Banner (level-up) in the middle of the screen.
        mgr.BannerText = MakeText(canvasGo.transform, "BannerText", "", 40, new Color(1f, 0.85f, 0.3f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(900f, 60f), TextAnchor.MiddleCenter);

        // Hint line above the button.
        mgr.HintText = MakeText(canvasGo.transform, "HintText", "Tap a waiting customer to serve them!", 22, Color.white,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 112f), new Vector2(900f, 30f), TextAnchor.MiddleCenter);

        // Next Customer button, bottom centre.
        var btnGo = new GameObject("NextCustomerButton");
        btnGo.transform.SetParent(canvasGo.transform);
        var btnRt = btnGo.AddComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0.5f, 0f);
        btnRt.anchorMax = new Vector2(0.5f, 0f);
        btnRt.anchoredPosition = new Vector2(0f, 48f);
        btnRt.sizeDelta = new Vector2(260f, 64f);
        var btnImg = btnGo.AddComponent<Image>();
        btnImg.sprite = LoadSprite("Assets/Art/white.png");
        btnImg.color = new Color(0.15f, 0.65f, 0.3f);
        btnImg.type = Image.Type.Simple;
        var button = btnGo.AddComponent<Button>();
        button.targetGraphic = btnImg;
        var colors = button.colors;
        colors.normalColor = new Color(0.15f, 0.65f, 0.3f);
        colors.highlightedColor = new Color(0.2f, 0.8f, 0.4f);
        colors.pressedColor = new Color(0.1f, 0.5f, 0.25f);
        button.colors = colors;
        MakeText(btnGo.transform, "ButtonText", "Next Customer", 26, Color.white,
            new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);
        mgr.NextCustomerButton = button;

        // Verification pass: prove every sprite has a real material before saving.
        foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (sr.sharedMaterial == null)
                Debug.LogError("BUILD_SHOP_SCENE NULL MATERIAL on " + sr.gameObject.name);
            else
                Debug.Log("BUILD_SHOP_SCENE material ok: " + sr.gameObject.name + " -> " + sr.sharedMaterial.shader.name);
        }
        Debug.Log("BUILD_SHOP_SCENE canvas mode=" + canvas.renderMode + " camera=" + (canvas.worldCamera != null ? canvas.worldCamera.name : "NULL"));

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/ShopScene.unity");
        AssetDatabase.Refresh();
        Debug.Log("SHOP_SCENE_BUILT Assets/Scenes/ShopScene.unity");
    }

    static GameObject Marker(string name, float x, float y)
    {
        var go = new GameObject(name);
        go.transform.position = new Vector3(x, y, 0f);
        return go;
    }

    static void AddBubble(GameObject parent, string text, int sortingOrder)
    {
        var bubbleObj = new GameObject("Bubble");
        bubbleObj.transform.SetParent(parent.transform);
        // Bubble sits HIGH above the customer's head (local y 4.5, world
        // y -2.77) so the text never crosses the baked shopkeeper in the
        // background: his head is at world y ~0.5 and his visible body
        // ends at the counter top (~y -1.5), both well above the bubble.
        bubbleObj.transform.localPosition = new Vector3(0f, 4.5f, 0f);
        var bubble = bubbleObj.AddComponent<TextMesh>();
        bubble.text = text;
        bubble.fontSize = 32;
        bubble.characterSize = 0.085f;
        bubble.anchor = TextAnchor.MiddleCenter;
        bubble.alignment = TextAlignment.Center;
        bubble.color = Color.white;
        bubbleObj.GetComponent<MeshRenderer>().sortingOrder = sortingOrder;

        var shadowObj = new GameObject("BubbleShadow");
        shadowObj.transform.SetParent(bubbleObj.transform);
        shadowObj.transform.localPosition = new Vector3(0.04f, -0.04f, 0f);
        var shadow = shadowObj.AddComponent<TextMesh>();
        shadow.text = text;
        shadow.fontSize = 32;
        shadow.characterSize = 0.085f;
        shadow.anchor = TextAnchor.MiddleCenter;
        shadow.alignment = TextAlignment.Center;
        shadow.color = Color.black;
        shadowObj.GetComponent<MeshRenderer>().sortingOrder = sortingOrder - 1;
    }

    static Sprite LoadSprite(string path)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) Debug.LogError("BUILD_SHOP_SCENE missing sprite: " + path);
        return sprite;
    }

    /// <summary>
    /// URP sprite material as a REAL asset file (Assets/Art/SpriteUnlit.mat).
    /// A `new Material()` assigned in code does NOT serialize into the scene
    /// file, which left every SpriteRenderer with a null material and Unity
    /// renders null-material sprites MAGENTA in URP. An asset reference
    /// serializes reliably, so create it once and reuse it.
    /// </summary>
    static Shader GetSpriteShader()
    {
        // Load via AssetDatabase: Shader.Find returns null for this package
        // shader in batchmode, which used to leave every sprite magenta.
        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>("Packages/com.unity.render-pipelines.universal/Shaders/2D/Sprite-Unlit-Default.shader");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
        if (shader == null)
        {
            Debug.LogError("BUILD_SHOP_SCENE: no URP 2D sprite shader found, sprites will render magenta");
            return null;
        }
        Debug.Log("BUILD_SHOP_SCENE sprite shader=" + shader.name);
        return shader;
    }

    // The Library import for shop-bg5 went bad (repeated target switches +
    // restarts + "Corrupted Library Detected"); the large texture renders as
    // a solid red (149,0,0) fallback under software GL in BOTH the Editor
    // and the WebGL player, and the WebGL-only RGBA32 fix did NOT help.
    // So force RGBA32 Uncompressed on EVERY platform (Default, Standalone,
    // WebGL), and delete the Library import cache so it reimports clean.
    static void SetWebGLUncompressed(string path)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        foreach (string platform in new string[] { "Default", "Standalone", "WebGL" })
        {
            var ps = ti.GetPlatformTextureSettings(platform);
            ps.overridden = true;
            ps.format = TextureImporterFormat.RGBA32;
            ps.textureCompression = TextureImporterCompression.Uncompressed;
            ps.maxTextureSize = 2048;
            ti.SetPlatformTextureSettings(ps);
        }
        ti.SaveAndReimport();
        Debug.Log("BUILD_SHOP_SCENE uncompressed all platforms: " + path);
    }

    static void SetSpriteImport(string path)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 100;
        ti.mipmapEnabled = false;
        ti.filterMode = FilterMode.Bilinear;
        ti.sRGBTexture = true;
        ti.alphaIsTransparency = true;
        ti.SaveAndReimport();
    }

    static void CreateCoinAndWhiteTextures()
    {
        // Gold coin (128x128, no text).
        var coin = new Texture2D(128, 128, TextureFormat.RGBA32, false);
        Color gold = new Color(1f, 0.8f, 0.15f);
        Color rim = new Color(0.85f, 0.6f, 0.05f);
        Color light = new Color(1f, 0.9f, 0.45f);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float dx = x - 63.5f, dy = y - 63.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                Color c = new Color(0f, 0f, 0f, 0f);
                if (d <= 60f)
                {
                    c = gold;
                    if (d > 52f) c = rim;
                    else if (d < 40f) c = Color.Lerp(light, gold, d / 40f);
                }
                coin.SetPixel(x, y, c);
            }
        }
        coin.Apply();
        File.WriteAllBytes("Assets/Art/coin.png", coin.EncodeToPNG());

        // Plain white 4x4 (UI panels / buttons).
        var white = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
                white.SetPixel(x, y, Color.white);
        white.Apply();
        File.WriteAllBytes("Assets/Art/white.png", white.EncodeToPNG());
        Debug.Log("BUILD_SHOP_SCENE coin.png + white.png written");
    }

    static Image MakeImage(Transform parent, string name, Color color,
                           Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.sprite = LoadSprite("Assets/Art/white.png");
        img.color = color;
        return img;
    }

    static Text MakeText(Transform parent, string name, string text, int fontSize, Color color,
                         Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size,
                         TextAnchor align)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        var t = go.AddComponent<Text>();
        t.text = text;
        t.font = _arial;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}
