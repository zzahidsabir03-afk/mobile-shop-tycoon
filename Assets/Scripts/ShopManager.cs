using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Chapter 1 shop controller (Phase 1: accessories selling):
/// spawns walk-in customers, serves them when the player clicks the
/// accessory they asked for, takes the cash (coins fly + SOLD popup),
/// buys stock from the wholesale STORE, ends the day with a summary.
/// Money: integer cents only, via GameState.
/// </summary>
public class ShopManager : MonoBehaviour
{
    public static ShopManager Instance;

    [Header("Art")]
    public Sprite CustomerStudentSprite;
    public Sprite CustomerUncleSprite;
    public Sprite CoinSprite;
    public Sprite ItemChargerSprite;
    public Sprite ItemCableSprite;
    public Sprite ItemCaseSprite;
    public Sprite ItemEarbudsSprite;

    [Header("Places (world)")]
    public Transform DoorPos;
    public Transform ShelfPos;
    public Transform CounterPos;
    public Transform RegisterPos;

    [Header("Shelf displays (built at runtime)")]
    public GameObject[] ShelfItemObjects;   // one per item in GameState.ItemOrder
    public TextMesh[] ShelfCountLabels;     // "x5" under each shelf item

    [Header("HUD")]
    public Text DayText;
    public Text CashText;
    public Text LevelText;
    public Text GoalText;
    public Image ProgressFill;
    public Button NextCustomerButton;
    public Text BannerText;
    public Text HintText;

    // Pegboard positions (world): the 4 accessories hang on EMPTY hooks
    // of the pegboard in shop-bg5 (the 4 baked pouches already occupy
    // the top row). Measured from the art: pegboard spans world
    // x -1.08..3.26, top row y ~0.49, second row y ~-0.38. Runtime
    // items sit on the second row so they never cover a baked pouch.
    // (Layout only: no gameplay logic changed. Was shop-bg4's
    // x 3.2..6.2, y 1.5, which would put the items over the video
    // wall in the new background.)
    static readonly float[] ShelfX = { -0.9f, -0.2f, 1.9f, 2.6f };
    const float ShelfY = -0.38f;
    const float ShelfItemHeight = 0.85f;

    Customer _activeCustomer;
    bool _spawnQueued;
    int _customerIndex;
    bool _dayEnded;
    bool _storeOpen;

    Shader _spriteShader;
    Font _uiFont;

    // Runtime UI (built on HUDCanvas at Start).
    GameObject _soldPanel;
    Text _soldNameText, _soldPriceText, _soldProfitText;
    GameObject _summaryPanel;
    Text _summaryTitle, _summaryBody;
    Button _nextDayButton;
    GameObject _storePanel;
    Text[] _storeRowTexts = new Text[4];
    Button _storeButton, _endDayButton;
    GameObject _storeArrow;
    float _arrowBaseY;
    GameObject _storeSign;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // The scene builder poses a static customer for the screenshot;
        // real gameplay spawns its own customers, so remove the pose.
        var pose = GameObject.Find("PoseCustomer");
        if (pose != null) Destroy(pose);

        _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // One material instance per SpriteRenderer (shared material makes
        // the batcher sample one texture for every sprite). The shader
        // comes from the Background's own material, never Shader.Find.
        var bg = GameObject.Find("Background");
        if (bg != null)
        {
            var bgSr = bg.GetComponent<SpriteRenderer>();
            if (bgSr != null && bgSr.sharedMaterial != null)
                _spriteShader = bgSr.sharedMaterial.shader;
        }
        if (_spriteShader == null)
            _spriteShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");

        BuildShelfItems();
        BuildStoreSignAndArrow();
        BuildSoldPopup();
        BuildStorePanel();
        BuildSummaryPanel();
        BuildHudButtons();

        UpdateHUD();
        UpdateShelfCounts();
        UpdateStoreArrow();
        if (BannerText != null) BannerText.text = "";
        if (HintText != null) HintText.text = "Tap the accessory the customer asks for!";
        if (NextCustomerButton != null)
            NextCustomerButton.onClick.AddListener(OnNextCustomerClicked);
        Invoke(nameof(SpawnCustomer), 1f);
    }

    void Update()
    {
        // Yellow arrow bobs gently while it is visible.
        if (_storeArrow != null && _storeArrow.activeSelf)
        {
            Vector3 p = _storeArrow.transform.position;
            p.y = _arrowBaseY + Mathf.Sin(Time.time * 3f) * 0.15f;
            _storeArrow.transform.position = p;
        }
    }

    // ------------------------------------------------------------------
    // Shelf items on the pegboard (clickable accessories)
    // ------------------------------------------------------------------

    Sprite ItemSprite(string id)
    {
        switch (id)
        {
            case "charger": return ItemChargerSprite;
            case "cable":   return ItemCableSprite;
            case "case":    return ItemCaseSprite;
            case "earbuds": return ItemEarbudsSprite;
            default:        return null;
        }
    }

    Material NewSpriteMaterial()
    {
        return _spriteShader != null ? new Material(_spriteShader) : null;
    }

    void BuildShelfItems()
    {
        ShelfItemObjects = new GameObject[GameState.ItemOrder.Length];
        ShelfCountLabels = new TextMesh[GameState.ItemOrder.Length];

        for (int i = 0; i < GameState.ItemOrder.Length; i++)
        {
            string id = GameState.ItemOrder[i];
            Sprite sprite = ItemSprite(id);
            var go = new GameObject("ShelfItem_" + id);
            go.transform.position = new Vector3(ShelfX[i], ShelfY, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 5;
            var mat = NewSpriteMaterial();
            if (mat != null) sr.sharedMaterial = mat;
            if (sprite != null)
            {
                float h = sprite.rect.height / sprite.pixelsPerUnit;
                float s = ShelfItemHeight / h;
                go.transform.localScale = Vector3.one * s;
                var col = go.AddComponent<BoxCollider2D>();
                col.size = sprite.bounds.size;
            }
            else
            {
                go.AddComponent<BoxCollider2D>().size = new Vector2(0.6f, 0.9f);
                Debug.LogError("SHOP shelf sprite missing for " + id);
            }
            var click = go.AddComponent<ShelfItem>();
            click.ItemId = id;
            ShelfItemObjects[i] = go;

            // Count label "x5" just below the item (world-space sibling so
            // it does not inherit the item's small scale).
            var label = MakeWorldLabel("x" + GameState.Items[id].Stock,
                new Vector3(ShelfX[i], ShelfY - 0.72f, 0f), 0.125f, Color.white, 8);
            ShelfCountLabels[i] = label;
        }
    }

    TextMesh MakeWorldLabel(string text, Vector3 pos, float scale, Color color, int sortingOrder)
    {
        var go = new GameObject("Label");
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * scale;
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.fontSize = 32;
        tm.characterSize = 0.085f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = sortingOrder;

        var sh = new GameObject("LabelShadow");
        sh.transform.SetParent(go.transform);
        sh.transform.localPosition = new Vector3(0.05f, -0.05f, 0f);
        var stm = sh.AddComponent<TextMesh>();
        stm.text = text;
        stm.fontSize = 32;
        stm.characterSize = 0.085f;
        stm.anchor = TextAnchor.MiddleCenter;
        stm.alignment = TextAlignment.Center;
        stm.color = Color.black;
        var smr = sh.GetComponent<MeshRenderer>();
        if (smr != null) smr.sortingOrder = sortingOrder - 1;
        return tm;
    }

    // ------------------------------------------------------------------
    // STORE sign on the left wall + yellow arrow (day 1, shelves empty)
    // ------------------------------------------------------------------

    Texture2D MakeSolidTexture(int w, int h, Color fill, Color border, int borderPx)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                bool edge = x < borderPx || y < borderPx || x >= w - borderPx || y >= h - borderPx;
                tex.SetPixel(x, y, edge ? border : fill);
            }
        tex.Apply();
        return tex;
    }

    Texture2D MakeArrowTexture()
    {
        // Yellow arrow pointing LEFT, 128x128, transparent background.
        var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
        Color yellow = new Color(1f, 0.8f, 0f);
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
                tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
        for (int y = 48; y < 80; y++)
            for (int x = 52; x < 122; x++)
                tex.SetPixel(x, y, yellow);
        for (int y = 0; y < 128; y++)
        {
            int half = 64 - Mathf.Abs(y - 64);
            if (half < 0) continue;
            for (int x = 8; x < 8 + half; x++)
                tex.SetPixel(x, y, yellow);
        }
        tex.Apply();
        return tex;
    }

    void BuildStoreSignAndArrow()
    {
        // STORE sign on the glass wall, left side by the door.
        _storeSign = new GameObject("StoreSign");
        _storeSign.transform.position = new Vector3(-7.6f, 0.8f, 0f);
        var signTex = MakeSolidTexture(256, 128,
            new Color(0.05f, 0.35f, 0.35f), new Color(0.9f, 0.9f, 0.9f), 6);
        var signSr = _storeSign.AddComponent<SpriteRenderer>();
        signSr.sprite = Sprite.Create(signTex,
            new Rect(0, 0, 256, 128), new Vector2(0.5f, 0.5f), 100f);
        signSr.sortingOrder = 5;
        var signMat = NewSpriteMaterial();
        if (signMat != null) signSr.sharedMaterial = signMat;
        _storeSign.transform.localScale = new Vector3(0.86f, 0.86f, 1f);
        var signCol = _storeSign.AddComponent<BoxCollider2D>();
        signCol.size = new Vector2(2.56f, 1.28f);
        _storeSign.AddComponent<StoreSign>();

        var signLabel = MakeWorldLabel("STORE", new Vector3(-7.6f, 0.8f, 0f), 0.25f, Color.white, 8);
        signLabel.gameObject.name = "StoreSignLabel";

        // Yellow arrow pointing left at the sign (hidden unless day 1 + empty shelves).
        _storeArrow = new GameObject("StoreArrow");
        _arrowBaseY = 0.8f;
        _storeArrow.transform.position = new Vector3(-6.1f, _arrowBaseY, 0f);
        var arrowTex = MakeArrowTexture();
        var arrowSr = _storeArrow.AddComponent<SpriteRenderer>();
        arrowSr.sprite = Sprite.Create(arrowTex,
            new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 100f);
        arrowSr.sortingOrder = 7;
        var arrowMat = NewSpriteMaterial();
        if (arrowMat != null) arrowSr.sharedMaterial = arrowMat;
        _storeArrow.transform.localScale = Vector3.one * 1.2f;
        _storeArrow.SetActive(false);
    }

    public void UpdateStoreArrow()
    {
        if (_storeArrow == null) return;
        bool show = GameState.Day == 1 && GameState.TotalStock() == 0 && !_dayEnded;
        _storeArrow.SetActive(show);
        if (show && HintText != null)
            HintText.text = "Shelves empty! Tap STORE (left wall) to buy stock.";
    }

    // ------------------------------------------------------------------
    // Customers
    // ------------------------------------------------------------------

    public void OnNextCustomerClicked()
    {
        if (_dayEnded) return;
        if (_activeCustomer == null && !_spawnQueued)
            SpawnCustomer();
    }

    public void SpawnCustomer()
    {
        if (_dayEnded) return;
        if (_storeOpen) { _spawnQueued = false; return; } // no new customers while buying stock
        if (_activeCustomer != null) return;
        _spawnQueued = false;
        if (NextCustomerButton != null) NextCustomerButton.interactable = false;

        // Alternate the two customer characters.
        Sprite sprite = (_customerIndex % 2 == 0) ? CustomerStudentSprite : CustomerUncleSprite;
        _customerIndex++;

        // Pick something that is actually in stock; if the shop is empty
        // the customer browses and leaves politely (Scene 1.1 behaviour).
        string wantId = PickInStockItemId();

        var go = new GameObject("Customer");
        go.transform.position = DoorPos.position;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 4;
        var mat = NewSpriteMaterial();
        if (mat != null) sr.sharedMaterial = mat;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.4f, 3.6f);
        col.offset = new Vector2(0f, 0.2f);
        go.transform.localScale = Vector3.one * 0.34f;

        var customer = go.AddComponent<Customer>();
        _activeCustomer = customer;
        customer.Setup(this, sprite, wantId,
            DoorPos.position, ShelfPos.position, CounterPos.position);
    }

    string PickInStockItemId()
    {
        var inStock = new List<string>();
        foreach (string id in GameState.ItemOrder)
            if (GameState.Items[id].Stock > 0) inStock.Add(id);
        if (inStock.Count == 0) return GameState.ItemOrder[0]; // will leave sad
        return inStock[Random.Range(0, inStock.Count)];
    }

    public void OnCustomerWaiting(Customer c)
    {
        if (HintText != null)
            HintText.text = "Customer wants " + GameState.Items[c.WantItemId].Name +
                " - tap it on the shelf!";
    }

    /// <summary>Player clicked a shelf accessory. Serve only if the waiting
    /// customer asked for exactly that item.</summary>
    public void TryServeWithItem(string id)
    {
        if (_dayEnded) return;
        if (_activeCustomer == null)
        {
            if (HintText != null) HintText.text = "No customer waiting yet.";
            return;
        }
        if (_activeCustomer.CurrentState != Customer.State.Waiting)
        {
            if (HintText != null) HintText.text = "Customer is still browsing...";
            return;
        }
        if (_activeCustomer.WantItemId != id)
        {
            if (HintText != null)
                HintText.text = "Customer wants " + GameState.Items[_activeCustomer.WantItemId].Name + ", not " +
                    GameState.Items[id].Name + "!";
            return;
        }
        ServeCustomer(_activeCustomer);
    }

    public void ServeCustomer(Customer c)
    {
        if (c != _activeCustomer) return;
        var item = GameState.Items[c.WantItemId];

        if (item.Stock <= 0)
        {
            // Nothing to sell: polite no-stock exit, no penalty (Scene 1.1).
            c.LeaveSad();
            _activeCustomer = null;
            if (HintText != null) HintText.text = "Out of stock! The customer left.";
            UpdateStoreArrow();
            QueueNextCustomer(2f);
            return;
        }

        item.Stock -= 1;
        GameState.CashCents += item.SellCents;
        GameState.DayRevenueCents += item.SellCents;
        GameState.DayCustomersServed += 1;

        // Coins fly from the customer to the register, "+$X" floats up.
        SpawnCoins(c.transform.position, RegisterPos.position, 5);
        SpawnFloatingText(c.transform.position + Vector3.up * 3.1f,
            "+" + GameState.FormatMoney(item.SellCents), new Color(0.2f, 0.8f, 0.3f));

        ShowSoldPopup(item);

        c.Serve();
        _activeCustomer = null;
        UpdateHUD();
        UpdateShelfCounts();
        UpdateStoreArrow();
        if (HintText != null)
            HintText.text = "Sold " + item.Name + " for " + GameState.FormatMoney(item.SellCents) + "!";

        if (GameState.CashCents >= GameState.GoalCents && GameState.Level == 1)
            LevelUp();

        QueueNextCustomer(2.5f);
    }

    void LevelUp()
    {
        GameState.Level = 2;
        GameState.GoalCents = 350000; // next gate: $3,500 (Level 3: Tariq)
        if (BannerText != null)
        {
            BannerText.text = "LEVEL 2 UNLOCKED: Used Phones!";
            CancelInvoke(nameof(ClearBanner));
            Invoke(nameof(ClearBanner), 3f);
        }
        UpdateHUD();
    }

    void ClearBanner()
    {
        if (BannerText != null) BannerText.text = "";
    }

    void QueueNextCustomer(float delay)
    {
        if (_spawnQueued) return;
        _spawnQueued = true;
        Invoke(nameof(SpawnCustomer), delay);
    }

    void SpawnCoins(Vector3 from, Vector3 to, int count)
    {
        if (CoinSprite == null) return;
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Coin");
            go.transform.position = from;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = CoinSprite;
            sr.sortingOrder = 8;
            var mat = NewSpriteMaterial();
            if (mat != null) sr.sharedMaterial = mat;
            var fly = go.AddComponent<CoinFly>();
            fly.Setup(CoinSprite, from + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0f, 0.4f), 0f),
                      to, i * 0.08f);
        }
    }

    void SpawnFloatingText(Vector3 pos, string message, Color color)
    {
        var go = new GameObject("FloatingText");
        go.transform.position = pos;
        var ft = go.AddComponent<FloatingText>();
        ft.Setup(message, color);
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 9;
    }

    public void UpdateHUD()
    {
        if (DayText != null) DayText.text = "Day " + GameState.Day;
        if (CashText != null) CashText.text = GameState.FormatMoney(GameState.CashCents);
        if (LevelText != null) LevelText.text = "L" + GameState.Level;
        if (GoalText != null) GoalText.text = "Goal " + GameState.FormatMoney(GameState.GoalCents);
        if (ProgressFill != null)
            ProgressFill.fillAmount = Mathf.Clamp01((float)GameState.CashCents / GameState.GoalCents);
        if (NextCustomerButton != null)
            NextCustomerButton.interactable = (_activeCustomer == null && !_spawnQueued && !_dayEnded);
        if (_endDayButton != null) _endDayButton.interactable = !_dayEnded;
    }

    public void UpdateShelfCounts()
    {
        for (int i = 0; i < GameState.ItemOrder.Length && i < ShelfCountLabels.Length; i++)
        {
            var item = GameState.Items[GameState.ItemOrder[i]];
            if (ShelfCountLabels[i] != null)
            {
                ShelfCountLabels[i].text = "x" + item.Stock;
                var shadow = ShelfCountLabels[i].transform.Find("LabelShadow");
                if (shadow != null)
                {
                    var stm = shadow.GetComponent<TextMesh>();
                    if (stm != null) stm.text = "x" + item.Stock;
                }
            }
            if (i < ShelfItemObjects.Length && ShelfItemObjects[i] != null)
                ShelfItemObjects[i].SetActive(item.Stock > 0);
        }
    }

    // ------------------------------------------------------------------
    // SOLD popup (name, price, profit)
    // ------------------------------------------------------------------

    void BuildSoldPopup()
    {
        var canvas = GameObject.Find("HUDCanvas");
        if (canvas == null) { Debug.LogError("SHOP no HUDCanvas for SOLD popup"); return; }

        _soldPanel = MakePanel(canvas.transform, "SoldPanel",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 90f), new Vector2(440f, 220f),
            new Color(0.05f, 0.05f, 0.05f, 0.92f));

        MakeUiText(_soldPanel.transform, "SoldTitle", "SOLD!", 40,
            new Color(1f, 0.85f, 0.3f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -58f), new Vector2(400f, 50f), TextAnchor.MiddleCenter);
        _soldNameText = MakeUiText(_soldPanel.transform, "SoldName", "", 28,
            Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -110f), new Vector2(400f, 40f), TextAnchor.MiddleCenter);
        _soldPriceText = MakeUiText(_soldPanel.transform, "SoldPrice", "", 26,
            new Color(0.2f, 0.8f, 0.3f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -152f), new Vector2(400f, 36f), TextAnchor.MiddleCenter);
        _soldProfitText = MakeUiText(_soldPanel.transform, "SoldProfit", "", 24,
            Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -188f), new Vector2(400f, 32f), TextAnchor.MiddleCenter);
        _soldPanel.SetActive(false);
    }

    void ShowSoldPopup(GameState.ItemDef item)
    {
        if (_soldPanel == null) return;
        if (_soldNameText != null) _soldNameText.text = item.Name;
        if (_soldPriceText != null) _soldPriceText.text = "Price: " + GameState.FormatMoney(item.SellCents);
        if (_soldProfitText != null)
            _soldProfitText.text = "Profit: +" + GameState.FormatMoney(item.SellCents - item.CostCents);
        _soldPanel.SetActive(true);
        CancelInvoke(nameof(HideSoldPopup));
        Invoke(nameof(HideSoldPopup), 2.5f);
    }

    void HideSoldPopup()
    {
        if (_soldPanel != null) _soldPanel.SetActive(false);
    }

    // ------------------------------------------------------------------
    // Wholesale STORE panel (buy stock)
    // ------------------------------------------------------------------

    void BuildStorePanel()
    {
        var canvas = GameObject.Find("HUDCanvas");
        if (canvas == null) return;

        _storePanel = MakePanel(canvas.transform, "StorePanel",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-140f, 0f), new Vector2(560f, 460f),
            new Color(0.05f, 0.05f, 0.05f, 0.95f));

        MakeUiText(_storePanel.transform, "StoreTitle", "WHOLESALE STORE", 30,
            new Color(1f, 0.85f, 0.3f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -48f), new Vector2(520f, 44f), TextAnchor.MiddleCenter);

        for (int i = 0; i < GameState.ItemOrder.Length; i++)
        {
            string id = GameState.ItemOrder[i];
            float y = -110f - i * 78f;
            var item = GameState.Items[id];

            MakeUiText(_storePanel.transform, "StoreRowName_" + id, item.Name, 24,
                Color.white, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(30f, y), new Vector2(240f, 36f), TextAnchor.MiddleLeft);
            _storeRowTexts[i] = MakeUiText(_storePanel.transform, "StoreRowInfo_" + id,
                "Cost " + GameState.FormatMoney(item.CostCents) + "  |  Stock x" + item.Stock, 20,
                new Color(0.8f, 0.8f, 0.8f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(30f, y - 34f), new Vector2(280f, 30f), TextAnchor.MiddleLeft);

            string buyId = id;
            var buyBtn = MakeUiButton(_storePanel.transform, "StoreBuy_" + id, "BUY",
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(440f, y - 18f), new Vector2(90f, 44f),
                new Color(0.15f, 0.65f, 0.3f));
            buyBtn.onClick.AddListener(() => BuyStock(buyId));
        }

        var closeBtn = MakeUiButton(_storePanel.transform, "StoreClose", "CLOSE",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 30f), new Vector2(160f, 52f),
            new Color(0.7f, 0.2f, 0.2f));
        closeBtn.onClick.AddListener(CloseStore);

        _storePanel.SetActive(false);
    }

    void RefreshStorePanel()
    {
        for (int i = 0; i < GameState.ItemOrder.Length; i++)
        {
            var item = GameState.Items[GameState.ItemOrder[i]];
            if (_storeRowTexts[i] != null)
                _storeRowTexts[i].text = "Cost " + GameState.FormatMoney(item.CostCents) +
                    "  |  Stock x" + item.Stock;
        }
    }

    public void OpenStore()
    {
        if (_storePanel == null) return;
        _storeOpen = true;
        RefreshStorePanel();
        _storePanel.SetActive(true);
    }

    public void CloseStore()
    {
        _storeOpen = false;
        if (_storePanel != null) _storePanel.SetActive(false);
        // Resume the customer flow if the shop is idle.
        if (_activeCustomer == null && !_spawnQueued && !_dayEnded)
            QueueNextCustomer(1f);
    }

    public void BuyStock(string id)
    {
        var item = GameState.Items[id];
        if (GameState.CashCents < item.CostCents)
        {
            if (HintText != null) HintText.text = "Not enough cash to buy " + item.Name + "!";
            return;
        }
        GameState.CashCents -= item.CostCents;
        item.Stock += 1;
        GameState.DayExpensesCents += item.CostCents;
        UpdateHUD();
        UpdateShelfCounts();
        UpdateStoreArrow();
        RefreshStorePanel();
        if (HintText != null)
            HintText.text = "Bought " + item.Name + " for " + GameState.FormatMoney(item.CostCents) + ".";
    }

    // ------------------------------------------------------------------
    // Day cycle + daily summary
    // ------------------------------------------------------------------

    void BuildSummaryPanel()
    {
        var canvas = GameObject.Find("HUDCanvas");
        if (canvas == null) return;

        _summaryPanel = MakePanel(canvas.transform, "SummaryPanel",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(560f, 430f),
            new Color(0.05f, 0.05f, 0.05f, 0.95f));

        _summaryTitle = MakeUiText(_summaryPanel.transform, "SummaryTitle", "Day 1 Summary", 32,
            new Color(1f, 0.85f, 0.3f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -52f), new Vector2(520f, 46f), TextAnchor.MiddleCenter);
        _summaryBody = MakeUiText(_summaryPanel.transform, "SummaryBody", "", 24,
            Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -230f), new Vector2(500f, 260f), TextAnchor.MiddleCenter);

        _nextDayButton = MakeUiButton(_summaryPanel.transform, "NextDayButton", "Start Day 2",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 32f), new Vector2(220f, 56f),
            new Color(0.15f, 0.65f, 0.3f));
        _nextDayButton.onClick.AddListener(OnNextDayClicked);

        _summaryPanel.SetActive(false);
    }

    public void OnEndDayClicked()
    {
        if (_dayEnded) return;
        _dayEnded = true;

        // Send the current customer home; no new customers today.
        if (_activeCustomer != null)
        {
            _activeCustomer.LeaveSad();
            _activeCustomer = null;
        }

        GameState.DayRentCents = GameState.RentCents;
        GameState.DayExpensesCents += GameState.RentCents;
        GameState.CashCents -= GameState.RentCents;

        ShowSummary();
        UpdateHUD();
        UpdateStoreArrow();
    }

    void ShowSummary()
    {
        if (_summaryPanel == null) return;
        int net = GameState.DayRevenueCents - GameState.DayExpensesCents;
        if (_summaryTitle != null)
            _summaryTitle.text = "Day " + GameState.Day + " Summary";
        if (_summaryBody != null)
            _summaryBody.text =
                "Revenue: " + GameState.FormatMoney(GameState.DayRevenueCents) + "\n" +
                "Stock bought: -" + GameState.FormatMoney(GameState.DayExpensesCents - GameState.DayRentCents) + "\n" +
                "Rent: -" + GameState.FormatMoney(GameState.DayRentCents) + "\n" +
                "Net profit: " + (net >= 0 ? "+" : "") + GameState.FormatMoney(net) + "\n" +
                "Customers served: " + GameState.DayCustomersServed;
        if (_nextDayButton != null)
        {
            var label = _nextDayButton.GetComponentInChildren<Text>();
            if (label != null) label.text = "Start Day " + (GameState.Day + 1);
        }
        _summaryPanel.SetActive(true);
    }

    public void OnNextDayClicked()
    {
        var leftover = GameObject.Find("Customer");
        if (leftover != null) Destroy(leftover);
        _activeCustomer = null;
        _spawnQueued = false;

        GameState.Day++;
        GameState.ResetDay();
        _dayEnded = false;

        if (_summaryPanel != null) _summaryPanel.SetActive(false);
        UpdateHUD();
        UpdateShelfCounts();
        UpdateStoreArrow();
        if (HintText != null) HintText.text = "Day " + GameState.Day + " - serve customers!";
        Invoke(nameof(SpawnCustomer), 1f);
    }

    // ------------------------------------------------------------------
    // HUD buttons (STORE + End Day)
    // ------------------------------------------------------------------

    void BuildHudButtons()
    {
        var canvas = GameObject.Find("HUDCanvas");
        if (canvas == null) return;

        // STORE button, top bar right end.
        var bar = GameObject.Find("TopBar");
        if (bar != null)
        {
            _storeButton = MakeUiButton(bar.transform, "StoreButton", "STORE",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-70f, 0f), new Vector2(110f, 44f),
                new Color(0.9f, 0.55f, 0.1f));
            _storeButton.onClick.AddListener(OpenStore);
        }

        // End Day button, bottom right.
        _endDayButton = MakeUiButton(canvas.transform, "EndDayButton", "End Day",
            new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-100f, 48f), new Vector2(180f, 64f),
            new Color(0.7f, 0.2f, 0.2f));
        _endDayButton.onClick.AddListener(OnEndDayClicked);
    }

    // ------------------------------------------------------------------
    // UI helpers (runtime panels/buttons on the HUD canvas)
    // ------------------------------------------------------------------

    GameObject MakePanel(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = color;
        return go;
    }

    Text MakeUiText(Transform parent, string name, string text, int fontSize, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, TextAnchor align)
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
        t.font = _uiFont;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    Button MakeUiButton(Transform parent, string name, string label,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = color;
        var button = go.AddComponent<Button>();
        button.targetGraphic = img;
        var colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = color * 1.2f;
        colors.pressedColor = color * 0.8f;
        button.colors = colors;
        MakeUiText(go.transform, "Label", label, 24, Color.white,
            new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter);
        return button;
    }
}
