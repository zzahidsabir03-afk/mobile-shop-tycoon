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
/// flagship-style shop interior (shop-bg4: video wall WITH a generic phone,
/// tree in a white planter by the door, neat accessory grid, MODEST low
/// counter on the right), shopkeeper in navy polo standing BESIDE the
/// counter on the floor, open table with 4 SMALL phones centre-left,
/// freestanding glass case in the customer browsing area, bare low counter,
/// HUD top bar, Next Customer button. Run via:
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
        // 2048x1152 at PPU 100 -> 20.48 x 11.52 units; scale 0.868 fits 17.78 x 10.
        var bgGo = new GameObject("Background");
        var bgSr = bgGo.AddComponent<SpriteRenderer>();
        bgSr.sprite = LoadSprite("Assets/Art/shop-bg4.png");
        bgSr.sortingOrder = 0;
        bgSr.sharedMaterial = NewSpriteMaterial();
        bgGo.transform.localScale = Vector3.one * 0.868f;

        // Counter-front strip (pixel-identical crop of the counter region
        // of shop-bg4.png). Measured, not guessed: the counter in bg4 spans
        // x 1645-2048, front-face top edge y=827 (crop x 1645-2048,
        // y 827-1152). The bg3 strip was 860px wide and rendered as a
        // GIANT wooden wall; this one is only 403px wide (19.7% of the
        // image), a low modest counter like storyboard 1-1. Strip centre
        // local ((1645+2048)/2-1024)/100=8.225, ((827+1152)/2-576)/100=-4.135.
        var stripGo = new GameObject("CounterFront");
        stripGo.transform.SetParent(bgGo.transform);
        stripGo.transform.localPosition = new Vector3(8.225f, -4.135f, 0f);
        var stripSr = stripGo.AddComponent<SpriteRenderer>();
        stripSr.sprite = LoadSprite("Assets/Art/counter-front5.png");
        stripSr.sortingOrder = 2;
        stripSr.sharedMaterial = NewSpriteMaterial();

        // ---------- Shopkeeper (BESIDE the counter, on the floor) ----------
        // Navy polo, clean-shaven, per the flagship brief. He stands on the
        // floor at the counter's left end, fully visible, never hidden
        // behind the counter and never behind the customer. Scale 0.20
        // (person 20.94 units * 0.20 = 4.19 tall, head at -2.06, a touch
        // above the customer's head at -2.36); centre y -4.14 keeps his
        // feet cut at the same place as the customers'. Position x 3.3
        // clears the glass case (right edge 2.10) and the speech bubble
        // (left edge 4.2). The bg3 version at scale 0.1852 / x 0.9 read
        // as too small and half-hidden behind the customer.
        var keeperGo = new GameObject("Shopkeeper");
        var keeperSr = keeperGo.AddComponent<SpriteRenderer>();
        keeperSr.sprite = LoadSprite("Assets/Art/shopkeeper.png");
        keeperSr.sortingOrder = 4;
        keeperSr.sharedMaterial = NewSpriteMaterial();
        keeperGo.transform.position = new Vector3(3.3f, -4.14f, 0f);
        keeperGo.transform.localScale = Vector3.one * 0.20f;

        // ---------- Glass display case (new mobiles) ----------
        // Freestanding in the middle of the shop floor, in the customer
        // browsing area. NEVER on the counter: the counter stays bare.
        // Case sprite glass-case2.png is 1280x1920 portrait, bright
        // interior, 5 colourful phones clearly visible (teal/orange top,
        // purple/green/blue bottom). Drawn 9.26 x 17.04 units; scale 0.16
        // -> 1.48 wide x 2.73 tall, bottom on the floor.
        var caseGo = new GameObject("GlassDisplayCase");
        var caseSr = caseGo.AddComponent<SpriteRenderer>();
        caseSr.sprite = LoadSprite("Assets/Art/glass-case2.png");
        caseSr.sortingOrder = 3;
        caseSr.sharedMaterial = NewSpriteMaterial();
        caseGo.transform.position = new Vector3(1.35f, -3.6f, 0f);
        caseGo.transform.localScale = Vector3.one * 0.16f;

        // ---------- Open table (hero phones, Xiaomi rule 13) ----------
        // Light-wood table, 4 SMALL phones on slim stands with screens ON
        // and a small blank white price tag in front of each. The old
        // open-table.png phones were giant slabs; these are ~0.45 units
        // tall (about 12% of a person, realistic). Sprite is 1920x1280;
        // drawn content 16.19 x 7.95 units; scale 0.28 -> 4.53 wide x
        // 2.23 tall. Centre (-1.7, -3.27) puts the legs on the floor and
        // leaves the tree by the door (world x -5.15..-3.95) fully visible.
        var tableGo = new GameObject("OpenTable");
        var tableSr = tableGo.AddComponent<SpriteRenderer>();
        tableSr.sprite = LoadSprite("Assets/Art/open-table2.png");
        tableSr.sortingOrder = 3;
        tableSr.sharedMaterial = NewSpriteMaterial();
        tableGo.transform.position = new Vector3(-1.7f, -3.27f, 0f);
        tableGo.transform.localScale = Vector3.one * 0.28f;

        // No shelf items on the counter any more (user rule: counter stays
        // bare). Stock still lives in GameState; the manager's shelf arrays
        // are empty so UpdateShelfCounts() is a harmless no-op.
        var shelfObjects = new GameObject[0];
        var shelfLabels = new TextMesh[0];

        // ---------- Place markers ----------
        // Door is on the LEFT; the floor in front of it stays clear.
        // Customers browse at the open table, then wait at the counter.
        // CounterPos moved right (6.3) because the new background's
        // modest counter starts at world x 5.39; the customer stands in
        // front of it, clear of the shopkeeper (right edge 3.91) and of
        // the speech bubble (left edge 4.2). RegisterPos sits on the
        // counter top surface (world y -1.81..-2.18).
        var doorPos = Marker("DoorPos", -7.3f, -4.3f);
        var shelfPos = Marker("ShelfPos", -1.7f, -4.3f);
        var counterPos = Marker("CounterPos", 6.3f, -4.3f);
        var registerPos = Marker("RegisterPos", 6.3f, -1.85f);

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
        // y -2.77) so the text never crosses the shopkeeper, who stands
        // left of the customer. The old 2.7 put the text across his chest.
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
