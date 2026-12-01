using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Chapter 1 shop controller (Scenes 1.1 + 1.2): spawns walk-in customers,
/// serves them on click, takes the cash, updates the HUD.
/// Money: integer cents only, via GameState.
/// </summary>
public class ShopManager : MonoBehaviour
{
    public static ShopManager Instance;

    [Header("Art")]
    public Sprite CustomerStudentSprite;
    public Sprite CustomerUncleSprite;
    public Sprite CoinSprite;

    [Header("Places (world)")]
    public Transform DoorPos;
    public Transform ShelfPos;
    public Transform CounterPos;
    public Transform RegisterPos;

    [Header("Shelf displays (built by the scene builder)")]
    public GameObject[] ShelfItemObjects;   // one per item in GameState.ItemOrder
    public TextMesh[] ShelfCountLabels;     // "x5" above each shelf item

    [Header("HUD")]
    public Text DayText;
    public Text CashText;
    public Text LevelText;
    public Text GoalText;
    public Image ProgressFill;
    public Button NextCustomerButton;
    public Text BannerText;
    public Text HintText;

    Customer _activeCustomer;
    bool _spawnQueued;
    int _customerIndex;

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

        UpdateHUD();
        UpdateShelfCounts();
        if (BannerText != null) BannerText.text = "";
        if (NextCustomerButton != null)
            NextCustomerButton.onClick.AddListener(OnNextCustomerClicked);
        Invoke(nameof(SpawnCustomer), 1f);
    }

    public void OnNextCustomerClicked()
    {
        if (_activeCustomer == null && !_spawnQueued)
            SpawnCustomer();
    }

    public void SpawnCustomer()
    {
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
        var inStock = new System.Collections.Generic.List<string>();
        foreach (string id in GameState.ItemOrder)
            if (GameState.Items[id].Stock > 0) inStock.Add(id);
        if (inStock.Count == 0) return GameState.ItemOrder[0]; // will leave sad
        return inStock[Random.Range(0, inStock.Count)];
    }

    public void OnCustomerWaiting(Customer c)
    {
        if (HintText != null)
            HintText.text = "Tap the customer to serve them!";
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
            QueueNextCustomer(2f);
            return;
        }

        item.Stock -= 1;
        GameState.CashCents += item.SellCents;

        // Coins fly from the customer to the register, "+$X" floats up.
        SpawnCoins(c.transform.position, RegisterPos.position, 5);
        SpawnFloatingText(c.transform.position + Vector3.up * 3.1f,
            "+" + GameState.FormatMoney(item.SellCents), new Color(0.2f, 0.8f, 0.3f));

        c.Serve();
        _activeCustomer = null;
        UpdateHUD();
        UpdateShelfCounts();
        if (HintText != null)
            HintText.text = "Sold " + item.Name + " for " + GameState.FormatMoney(item.SellCents) + "!";

        if (GameState.CashCents >= GameState.GoalCents && GameState.Level == 1)
            LevelUp();

        QueueNextCustomer(2.5f);
    }

    void LevelUp()
    {
        GameState.Level = 2;
        GameState.GoalCents = 250000; // next gate: $2,500 (Chapter 2 approach)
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
            NextCustomerButton.interactable = (_activeCustomer == null && !_spawnQueued);
    }

    public void UpdateShelfCounts()
    {
        for (int i = 0; i < GameState.ItemOrder.Length && i < ShelfCountLabels.Length; i++)
        {
            var item = GameState.Items[GameState.ItemOrder[i]];
            if (ShelfCountLabels[i] != null)
                ShelfCountLabels[i].text = "x" + item.Stock;
            if (i < ShelfItemObjects.Length && ShelfItemObjects[i] != null)
                ShelfItemObjects[i].SetActive(item.Stock > 0);
        }
    }
}
