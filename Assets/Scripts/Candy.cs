using System.Collections;
using UnityEngine;

public class Candy : MonoBehaviour
{
    public Rigidbody2D Body { get; private set; }

    bool done; // eaten or fell off screen

    public static Candy Create(Transform parent, Vector2 pos)
    {
        var go = new GameObject("Candy");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        var candy = go.AddComponent<Candy>();
        var body = go.AddComponent<Rigidbody2D>();
        body.gravityScale = 1.7f;
        body.linearDamping = 0.05f;
        body.angularDamping = 0.6f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        candy.Body = body;

        var col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.38f;

        var main = new GameObject("Sprite").AddComponent<SpriteRenderer>();
        main.transform.SetParent(go.transform, false);
        main.transform.localScale = Vector3.one * 0.8f;
        main.sprite = Art.Circle(128, new Color(0.92f, 0.23f, 0.33f), new Color(0.65f, 0.1f, 0.18f));
        main.sortingOrder = 6;

        var shine = new GameObject("Shine").AddComponent<SpriteRenderer>();
        shine.transform.SetParent(go.transform, false);
        shine.transform.localPosition = new Vector3(-0.13f, 0.15f, 0f);
        shine.transform.localScale = Vector3.one * 0.22f;
        shine.sprite = Art.Soft(64, new Color(1f, 1f, 1f, 0.75f));
        shine.sortingOrder = 7;

        return candy;
    }

    void Update()
    {
        if (done) return;
        if (transform.position.y < Game.I.ViewBottom - 1.5f)
        {
            done = true;
            Game.I.OnCandyLost();
        }
    }

    public void Eat(Vector2 mouthPos)
    {
        if (done) return;
        done = true;
        Body.simulated = false;
        StartCoroutine(EatAnim(mouthPos));
    }

    IEnumerator EatAnim(Vector2 mouthPos)
    {
        Vector3 start = transform.position;
        Vector3 scale = transform.localScale;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
        {
            transform.position = Vector3.Lerp(start, mouthPos, t);
            transform.localScale = scale * (1f - 0.85f * t);
            yield return null;
        }
        gameObject.SetActive(false);
    }
}
