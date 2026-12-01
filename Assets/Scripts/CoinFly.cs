using UnityEngine;

/// <summary>One gold coin that arcs from the customer to the cash register, then vanishes.</summary>
public class CoinFly : MonoBehaviour
{
    Vector3 _from, _to;
    float _delay, _t;
    float _duration = 0.7f;
    float _arcHeight = 1.4f;

    public void Setup(Sprite sprite, Vector3 from, Vector3 to, float delay)
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.sprite = sprite;
        _from = from;
        _to = to;
        _delay = delay;
        transform.position = from;
        transform.localScale = Vector3.one * 0.22f;
    }

    void Update()
    {
        if (_delay > 0f) { _delay -= Time.deltaTime; return; }
        _t += Time.deltaTime;
        float k = Mathf.Clamp01(_t / _duration);
        Vector3 p = Vector3.Lerp(_from, _to, k);
        p.y += _arcHeight * 4f * k * (1f - k);
        transform.position = p;
        // Spin + shrink at the end.
        transform.localScale = Vector3.one * (0.22f * (1f - k * 0.3f));
        if (k >= 1f) Destroy(gameObject);
    }
}
