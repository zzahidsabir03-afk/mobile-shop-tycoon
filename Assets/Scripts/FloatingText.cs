using UnityEngine;

/// <summary>Floating "+$6.00" tag: rises and fades, then destroys itself.</summary>
public class FloatingText : MonoBehaviour
{
    float _life = 1.2f;
    float _t;
    TextMesh _text;

    public void Setup(string message, Color color)
    {
        _text = GetComponent<TextMesh>();
        if (_text == null) _text = gameObject.AddComponent<TextMesh>();
        _text.text = message;
        _text.fontSize = 40;
        _text.characterSize = 0.09f;
        _text.anchor = TextAnchor.MiddleCenter;
        _text.alignment = TextAlignment.Center;
        _text.color = color;
    }

    void Update()
    {
        _t += Time.deltaTime;
        transform.position += Vector3.up * 0.9f * Time.deltaTime;
        if (_text != null)
        {
            Color c = _text.color;
            c.a = Mathf.Clamp01(1f - (_t / _life));
            _text.color = c;
        }
        if (_t >= _life) Destroy(gameObject);
    }
}
