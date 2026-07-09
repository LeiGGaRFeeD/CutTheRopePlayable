using System.Collections;
using UnityEngine;

public class OmNom : MonoBehaviour
{
    static readonly Vector3 MouthClosed = new Vector3(0.7f, 0.13f, 1f);
    static readonly Vector3 MouthOpen = new Vector3(0.95f, 0.72f, 1f);
    static readonly Vector3 EyeScale = new Vector3(0.5f, 0.5f, 1f);
    static readonly Vector3 EyeHappy = new Vector3(0.5f, 0.16f, 1f);

    Transform body;
    Transform eyeL, eyeR, pupilL, pupilR, mouth;
    Vector3 pupilBaseL, pupilBaseR;
    bool eating;
    float openAmount;

    public static OmNom Create(Vector2 pos)
    {
        var go = new GameObject("OmNom");
        go.transform.position = pos;
        var om = go.AddComponent<OmNom>();

        var trigger = go.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = 0.9f;
        trigger.offset = new Vector2(0f, 0.35f);

        Part(go.transform, "Shadow", Art.Soft(96, new Color(0f, 0f, 0f, 0.3f)),
            new Vector2(0f, -0.95f), new Vector3(2f, 0.55f, 1f), 3);

        om.body = new GameObject("Body").transform;
        om.body.SetParent(go.transform, false);

        Part(om.body, "Torso", Art.RoundedRect(220, 200, 60f, new Color(0.42f, 0.72f, 0.28f)),
            Vector2.zero, new Vector3(1.75f, 1.5f, 1f), 4);

        om.eyeL = Part(om.body, "EyeL", Art.Circle(96, Color.white, new Color(0.85f, 0.9f, 0.85f), 0.08f),
            new Vector2(-0.34f, 0.42f), EyeScale, 6);
        om.eyeR = Part(om.body, "EyeR", Art.Circle(96, Color.white, new Color(0.85f, 0.9f, 0.85f), 0.08f),
            new Vector2(0.34f, 0.42f), EyeScale, 6);

        var pupilSprite = Art.Circle(64, new Color(0.15f, 0.1f, 0.08f), new Color(0.15f, 0.1f, 0.08f));
        om.pupilL = Part(om.body, "PupilL", pupilSprite, new Vector2(-0.34f, 0.42f), Vector3.one * 0.2f, 7);
        om.pupilR = Part(om.body, "PupilR", pupilSprite, new Vector2(0.34f, 0.42f), Vector3.one * 0.2f, 7);
        om.pupilBaseL = om.pupilL.localPosition;
        om.pupilBaseR = om.pupilR.localPosition;

        om.mouth = Part(om.body, "Mouth", Art.Circle(128, new Color(0.28f, 0.12f, 0.1f), new Color(0.2f, 0.08f, 0.07f)),
            new Vector2(0f, -0.08f), MouthClosed, 6);

        return om;
    }

    static Transform Part(Transform parent, string name, Sprite sprite, Vector2 localPos, Vector3 scale, int order)
    {
        var sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(parent, false);
        sr.transform.localPosition = localPos;
        sr.transform.localScale = scale;
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr.transform;
    }

    void Update()
    {
        var candy = Game.I.CurrentCandy;
        bool candyAlive = candy && candy.isActiveAndEnabled;

        bool wantOpen = eating ||
            (candyAlive && Vector2.Distance(candy.transform.position, transform.position) < 2.6f);
        openAmount = Mathf.MoveTowards(openAmount, wantOpen ? 1f : 0f, Time.deltaTime * 5f);
        mouth.localScale = Vector3.Lerp(MouthClosed, MouthOpen, openAmount);

        if (candyAlive && !eating)
        {
            Vector3 dir = (candy.transform.position - transform.position).normalized * 0.055f;
            pupilL.localPosition = pupilBaseL + dir;
            pupilR.localPosition = pupilBaseR + dir;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (eating) return;
        var candy = other.GetComponent<Candy>();
        if (!candy) return;

        eating = true;
        candy.Eat(transform.position + new Vector3(0f, -0.02f, 0f));
        Game.I.OnCandyEaten();
        StartCoroutine(EatReact());
    }

    public void ResetFace()
    {
        eating = false;
        openAmount = 0f;
        eyeL.localScale = eyeR.localScale = EyeScale;
        pupilL.gameObject.SetActive(true);
        pupilR.gameObject.SetActive(true);
        body.localScale = Vector3.one;
    }

    IEnumerator EatReact()
    {
        yield return new WaitForSeconds(0.32f);
        eating = false;

        // happy squash-and-stretch; eyes and pupils stay visible, just a soft
        // squint that eases back to normal so nothing ever disappears
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
        {
            float wave = Mathf.Sin(t * Mathf.PI);
            body.localScale = new Vector3(1f + wave * 0.12f, 1f - wave * 0.12f, 1f);
            eyeL.localScale = eyeR.localScale = Vector3.Lerp(EyeScale, EyeHappy, wave * 0.6f);
            yield return null;
        }
        body.localScale = Vector3.one;
        eyeL.localScale = eyeR.localScale = EyeScale;
    }
}
