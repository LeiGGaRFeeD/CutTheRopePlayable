using UnityEngine;

public class Star : MonoBehaviour
{
    const float BaseScale = 0.55f;

    Transform visual;
    bool taken;

    public static Star Create(Transform parent, Vector2 pos)
    {
        var go = new GameObject("Star");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        var star = go.AddComponent<Star>();
        var trigger = go.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = 0.45f;

        var glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
        glow.transform.SetParent(go.transform, false);
        glow.transform.localScale = Vector3.one * 1.2f;
        glow.sprite = Art.Soft(96, new Color(1f, 0.9f, 0.4f, 0.35f));
        glow.sortingOrder = 4;

        var sr = new GameObject("Sprite").AddComponent<SpriteRenderer>();
        sr.transform.SetParent(go.transform, false);
        sr.transform.localScale = Vector3.one * BaseScale;
        sr.sprite = Art.StarShape(128, new Color(1f, 0.8f, 0.15f));
        sr.sortingOrder = 5;
        star.visual = sr.transform;

        return star;
    }

    void Update()
    {
        if (!taken)
            visual.localScale = Vector3.one * (BaseScale + Mathf.Sin(Time.time * 4f) * 0.04f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (taken || !other.GetComponent<Candy>()) return;
        taken = true;
        Game.I.OnStarCollected(transform.position);
        Destroy(gameObject);
    }
}
