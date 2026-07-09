using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Game : MonoBehaviour
{
    public static Game I { get; private set; }

    public static readonly Color RopeColor = new Color(0.55f, 0.36f, 0.2f);

    const int MaxFails = 3;

    static readonly Vector2 CandyStart = new Vector2(0f, 3.1f);
    static readonly Vector2 StarPos = new Vector2(0f, -0.8f);
    static readonly Vector2 OmNomPos = new Vector2(0f, -3.9f);
    static readonly Vector2[] Anchors =
    {
        new Vector2(-2.4f, 5.2f),
        new Vector2(0f, 5.7f),
        new Vector2(2.4f, 5.2f),
    };

    public Material SpriteMat { get; private set; }
    public Candy CurrentCandy => candy;
    public float ViewBottom => -cam.orthographicSize;

    Camera cam;
    SpriteRenderer bg;
    Vector2 bgSize;
    Transform level;
    OmNom omNom;
    Candy candy;
    GameUI ui;
    readonly List<Rope> ropes = new List<Rope>();

    SpriteRenderer hint;
    Coroutine hintCo;
    float idleTime;
    bool everCut;

    int fails;
    bool over, restarting;
    bool dragging;
    Vector2 lastPointer;

    void Awake()
    {
        I = this;
        cam = Camera.main;
        Application.targetFrameRate = 60;

        // grab the pipeline's default sprite material for line renderers
        var probe = new GameObject("probe").AddComponent<SpriteRenderer>();
        SpriteMat = probe.sharedMaterial;
        Destroy(probe.gameObject);

        bg = new GameObject("Background").AddComponent<SpriteRenderer>();
        bg.sprite = Art.VGradient(new Color(1f, 0.94f, 0.78f), new Color(0.93f, 0.74f, 0.47f));
        bg.sortingOrder = -10;
        bgSize = bg.sprite.bounds.size;

        hint = new GameObject("Hint").AddComponent<SpriteRenderer>();
        hint.sprite = Art.Soft(96, Color.white);
        hint.sortingOrder = 20;
        hint.transform.localScale = Vector3.one * 0.9f;
        hint.enabled = false;

        omNom = OmNom.Create(OmNomPos);
        ui = GameUI.Create();
        BuildLevel();
    }

    void BuildLevel()
    {
        if (level) Destroy(level.gameObject);
        level = new GameObject("Level").transform;

        candy = Candy.Create(level, CandyStart);
        ropes.Clear();
        foreach (var a in Anchors)
            ropes.Add(Rope.Create(level, a, candy));
        Star.Create(level, StarPos);

        everCut = false;
        idleTime = 0f;
    }

    void Update()
    {
        if (over) return;

        bool pressed = Input.GetMouseButton(0);
        Vector2 screen = Input.mousePosition;
        if (Input.touchCount > 0)
        {
            pressed = true;
            screen = Input.GetTouch(0).position;
        }

        if (pressed)
        {
            Vector2 world = cam.ScreenToWorldPoint(screen);
            if (dragging && (world - lastPointer).sqrMagnitude > 0.0004f)
                CutAlong(lastPointer, world);
            lastPointer = world;
            dragging = true;
            idleTime = 0f;
            HideHint();
        }
        else
        {
            dragging = false;
            idleTime += Time.deltaTime;
            if (!everCut && !restarting && idleTime > 1.2f && hintCo == null)
                hintCo = StartCoroutine(HintLoop());
        }
    }

    void LateUpdate()
    {
        // keep the whole play area visible on any aspect ratio
        cam.orthographicSize = Mathf.Max(6.5f, 3.8f / cam.aspect);
        float h = cam.orthographicSize * 2f + 0.5f;
        float w = h * cam.aspect + 0.5f;
        bg.transform.localScale = new Vector3(w / bgSize.x, h / bgSize.y, 1f);
    }

    void CutAlong(Vector2 from, Vector2 to)
    {
        foreach (var rope in ropes)
        {
            if (rope && rope.Alive && rope.TryCut(from, to))
                everCut = true;
        }
    }

    public void OnRopeCut(Vector2 at)
    {
        SpawnBurst(at, Art.Circle(32, RopeColor, RopeColor), 6, 2.2f, 0.12f);
    }

    public void OnStarCollected(Vector2 at)
    {
        SpawnBurst(at, Art.StarShape(48, new Color(1f, 0.85f, 0.3f)), 8, 2.8f, 0.18f);
    }

    public void OnCandyEaten()
    {
        if (over) return;
        over = true;
        HideHint();
        foreach (var rope in ropes)
            if (rope && rope.Alive) rope.Release();
        StartCoroutine(WinFlow());
    }

    public void OnCandyLost()
    {
        if (over || restarting) return;
        restarting = true;
        fails++;
        StartCoroutine(RestartFlow());
    }

    IEnumerator WinFlow()
    {
        yield return new WaitForSeconds(1.1f);
        ui.ShowEndCard(true);
    }

    IEnumerator RestartFlow()
    {
        yield return new WaitForSeconds(0.7f);
        if (fails >= MaxFails)
        {
            over = true;
            ui.ShowEndCard(false);
        }
        else
        {
            BuildLevel();
            omNom.ResetFace();
        }
        restarting = false;
    }

    IEnumerator HintLoop()
    {
        while (true)
        {
            Rope target = null;
            foreach (var rope in ropes)
                if (rope && rope.Alive) { target = rope; break; }
            if (!target) break;

            Vector2 mid = target.Midpoint;
            Vector2 from = mid + new Vector2(-0.8f, -0.5f);
            Vector2 to = mid + new Vector2(0.8f, 0.3f);
            hint.enabled = true;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
            {
                hint.transform.position = Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                var c = hint.color;
                c.a = Mathf.Clamp01(Mathf.Min(t, 1f - t) * 4f);
                hint.color = c;
                yield return null;
            }
            hint.enabled = false;
            yield return new WaitForSeconds(0.5f);
        }
        hintCo = null;
    }

    void HideHint()
    {
        if (hintCo != null)
        {
            StopCoroutine(hintCo);
            hintCo = null;
        }
        hint.enabled = false;
    }

    public void SpawnBurst(Vector2 pos, Sprite sprite, int count, float speed, float size)
    {
        for (int i = 0; i < count; i++)
        {
            var sr = new GameObject("particle").AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 15;
            sr.transform.position = pos;
            sr.transform.localScale = Vector3.one * (size * Random.Range(0.7f, 1.3f));
            StartCoroutine(Particle(sr, speed));
        }
    }

    IEnumerator Particle(SpriteRenderer sr, float speed)
    {
        Vector2 vel = Random.insideUnitCircle.normalized * (speed * Random.Range(0.5f, 1f));
        float life = Random.Range(0.35f, 0.55f);
        Vector3 baseScale = sr.transform.localScale;
        for (float t = 0f; t < 1f; t += Time.deltaTime / life)
        {
            vel += Vector2.down * (6f * Time.deltaTime);
            sr.transform.position += (Vector3)(vel * Time.deltaTime);
            sr.transform.localScale = baseScale * (1f - t);
            yield return null;
        }
        Destroy(sr.gameObject);
    }
}
