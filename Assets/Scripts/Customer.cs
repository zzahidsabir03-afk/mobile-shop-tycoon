using UnityEngine;

/// <summary>
/// One walk-in customer: door -> shelf (browse) -> counter (wait) -> served -> door.
/// Click the customer while Waiting to serve them (OnMouseDown needs a Collider2D).
/// </summary>
public class Customer : MonoBehaviour
{
    public enum State { Entering, Browsing, ToCounter, Waiting, Served, Leaving, LeavingSad }

    public State CurrentState = State.Entering;
    public string WantItemId;
    public string WantText;

    public float WalkSpeed = 2.4f;

    Vector3 _doorPos, _shelfPos, _counterPos;
    float _stateTimer;
    float _baseY;
    float _bobPhase;
    bool _walking;
    TextMesh _bubble;
    TextMesh _bubbleShadow;
    ShopManager _manager;

    void Awake()
    {
        _baseY = transform.position.y;
    }

    public void Setup(ShopManager manager, Sprite sprite, string wantItemId,
                      Vector3 doorPos, Vector3 shelfPos, Vector3 counterPos)
    {
        _manager = manager;
        WantItemId = wantItemId;
        WantText = GameState.Items[wantItemId].WantText;
        _doorPos = doorPos;
        _shelfPos = shelfPos;
        _counterPos = counterPos;

        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.sprite = sprite;
        transform.position = doorPos;
        _baseY = doorPos.y;

        // Speech bubble (hidden until Waiting).
        var bubbleObj = new GameObject("Bubble");
        bubbleObj.transform.SetParent(transform);
        bubbleObj.transform.localPosition = new Vector3(0f, 2.7f, 0f);
        _bubble = bubbleObj.AddComponent<TextMesh>();
        _bubble.fontSize = 32;
        _bubble.characterSize = 0.085f;
        _bubble.anchor = TextAnchor.MiddleCenter;
        _bubble.alignment = TextAlignment.Center;
        _bubble.color = Color.white;
        _bubble.text = "";

        var shadowObj = new GameObject("BubbleShadow");
        shadowObj.transform.SetParent(bubbleObj.transform);
        shadowObj.transform.localPosition = new Vector3(0.04f, -0.04f, 0f);
        _bubbleShadow = shadowObj.AddComponent<TextMesh>();
        _bubbleShadow.fontSize = 32;
        _bubbleShadow.characterSize = 0.085f;
        _bubbleShadow.anchor = TextAnchor.MiddleCenter;
        _bubbleShadow.alignment = TextAlignment.Center;
        _bubbleShadow.color = Color.black;
        _bubbleShadow.text = "";
        // Shadow must render behind the white text.
        var shadowSr = shadowObj.GetComponent<MeshRenderer>();
        if (shadowSr != null) shadowSr.sortingOrder = -1;

        CurrentState = State.Entering;
    }

    void Update()
    {
        switch (CurrentState)
        {
            case State.Entering:
                _walking = MoveTowards(_shelfPos);
                if (!_walking) { CurrentState = State.Browsing; _stateTimer = 2f; }
                break;
            case State.Browsing:
                _stateTimer -= Time.deltaTime;
                if (_stateTimer <= 0f) CurrentState = State.ToCounter;
                break;
            case State.ToCounter:
                _walking = MoveTowards(_counterPos);
                if (!_walking)
                {
                    CurrentState = State.Waiting;
                    ShowBubble(WantText);
                    _manager.OnCustomerWaiting(this);
                }
                break;
            case State.Waiting:
                // Idle: gentle bob, waits for the player to click.
                break;
            case State.Served:
                _stateTimer -= Time.deltaTime;
                if (_stateTimer <= 0f) { CurrentState = State.Leaving; HideBubble(); }
                break;
            case State.Leaving:
            case State.LeavingSad:
                _walking = MoveTowards(_doorPos);
                if (!_walking) Destroy(gameObject);
                break;
        }

        // Walk bob (visual only, never touches game state).
        if (_walking)
        {
            _bobPhase += Time.deltaTime * 10f;
            Vector3 p = transform.position;
            p.y = _baseY + Mathf.Abs(Mathf.Sin(_bobPhase)) * 0.06f;
            transform.position = p;
        }
        else
        {
            Vector3 p = transform.position;
            p.y = _baseY;
            transform.position = p;
        }
    }

    bool MoveTowards(Vector3 target)
    {
        Vector3 p = transform.position;
        Vector3 dest = new Vector3(target.x, _baseY, p.z);
        float step = WalkSpeed * Time.deltaTime;
        if (Vector3.Distance(p, dest) <= step)
        {
            transform.position = dest;
            return false;
        }
        transform.position = Vector3.MoveTowards(p, dest, step);
        return true;
    }

    void OnMouseDown()
    {
        if (CurrentState == State.Waiting && _manager != null)
            _manager.ServeCustomer(this);
    }

    public void Serve()
    {
        ShowBubble("Thank you!");
        CurrentState = State.Served;
        _stateTimer = 0.7f;
    }

    public void LeaveSad()
    {
        ShowBubble("No stock today...");
        CurrentState = State.LeavingSad;
    }

    void ShowBubble(string text)
    {
        if (_bubble != null) _bubble.text = text;
        if (_bubbleShadow != null) _bubbleShadow.text = text;
    }

    void HideBubble()
    {
        ShowBubble("");
    }
}
