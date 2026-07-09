using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Vertical dodge racer: the road scrolls down, enemy cars come at you, steer to
// weave between them. Crash ends the run. Everything is built from code.
public class Game : MonoBehaviour
{
    public static Game I { get; private set; }

    const float RoadHalf = 2.4f;          // road spans -RoadHalf..RoadHalf
    static readonly float[] Lanes = { -1.5f, 0f, 1.5f };
    const float CarHalfW = 0.45f;
    const float CarHalfL = 0.85f;
    const float PlayerY = -4.2f;
    const float TopY = 8f;
    const float KillY = -8f;

    const float StartSpeed = 6f;
    const float MaxSpeed = 13f;
    const float Accel = 0.16f;            // speed gained per second
    const float StartSpawn = 1.15f;
    const float MinSpawn = 0.55f;

    enum State { Playing, Over }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (I) return;
        new GameObject("Game").AddComponent<Game>();
    }

    Camera cam;
    RacerUI ui;
    Transform player;
    readonly List<Transform> enemies = new List<Transform>();
    readonly List<Transform> dashes = new List<Transform>();

    State state;
    float speed;
    float distance;
    float spawnTimer;
    float targetX;
    int lastLane = -1;

    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        SetupScene();
        ui = RacerUI.Create();
        NewGame();
    }

    void SetupScene()
    {
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 6f;
        cam.transform.position = new Vector3(0, 0, -10);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.30f, 0.55f, 0.28f); // grass

        // road
        MakeSprite(transform, Art.Rect(new Color(0.22f, 0.23f, 0.26f)),
            new Vector3(0, 0, 0), new Vector3(RoadHalf * 2f, 26f, 1f), -5);
        // curb lines
        MakeSprite(transform, Art.Rect(new Color(0.95f, 0.95f, 0.95f)),
            new Vector3(-RoadHalf, 0, 0), new Vector3(0.12f, 26f, 1f), -4);
        MakeSprite(transform, Art.Rect(new Color(0.95f, 0.95f, 0.95f)),
            new Vector3(RoadHalf, 0, 0), new Vector3(0.12f, 26f, 1f), -4);

        // scrolling lane dashes on the two dividers
        foreach (float dx in new[] { -0.75f, 0.75f })
            for (int i = 0; i < 9; i++)
            {
                var d = MakeSprite(transform, Art.Rect(new Color(0.9f, 0.85f, 0.35f)),
                    new Vector3(dx, -7f + i * 1.6f, 0), new Vector3(0.1f, 0.8f, 1f), -4);
                dashes.Add(d);
            }
    }

    void NewGame()
    {
        foreach (var e in enemies) if (e) Destroy(e.gameObject);
        enemies.Clear();

        if (player) Destroy(player.gameObject);
        player = BuildCar(new Color(0.86f, 0.24f, 0.26f), false).transform;
        player.position = new Vector3(0, PlayerY, 0);
        targetX = 0f;

        state = State.Playing;
        speed = StartSpeed;
        distance = 0f;
        spawnTimer = 0.6f;
        lastLane = -1;

        ui.SetDistance(0);
        ui.HideEndCard();
    }

    void Update()
    {
        float dt = Time.deltaTime;

        // scroll the dashes for the sense of speed (always, even on game over)
        float scroll = speed * dt;
        foreach (var d in dashes)
        {
            var p = d.position;
            p.y -= scroll;
            if (p.y < -7.2f) p.y += 14.4f;
            d.position = p;
        }

        if (state == State.Playing)
        {
            speed = Mathf.Min(speed + Accel * dt, MaxSpeed);
            distance += scroll;
            ui.SetDistance(Mathf.FloorToInt(distance));

            Steer(dt);
            MoveEnemies(dt);
            Spawn(dt);
            CheckCrash();
        }
        else if (Input.GetMouseButtonDown(0) && !ui.PointerOverButton())
        {
            NewGame();
        }
    }

    void Steer(float dt)
    {
        bool pressed = false;
        Vector2 screen = Input.mousePosition;
        if (Input.touchCount > 0) { pressed = true; screen = Input.GetTouch(0).position; }
        else if (Input.GetMouseButton(0)) { pressed = true; }

        float limit = RoadHalf - CarHalfW;
        if (pressed)
        {
            Vector3 w = cam.ScreenToWorldPoint(screen);
            targetX = Mathf.Clamp(w.x, -limit, limit);
        }
        float kb = (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? -1f : 0f)
                 + (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f);
        if (kb != 0f) targetX = Mathf.Clamp(targetX + kb * 9f * dt, -limit, limit);

        var pos = player.position;
        pos.x = Mathf.MoveTowards(pos.x, targetX, 16f * dt);
        // slight tilt toward movement for juice
        float tilt = Mathf.Clamp((targetX - pos.x) * 40f, -12f, 12f);
        player.rotation = Quaternion.Euler(0, 0, tilt);
        player.position = pos;
    }

    void MoveEnemies(float dt)
    {
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            var e = enemies[i];
            var p = e.position;
            p.y -= (speed + 1.5f) * dt; // slightly faster than the road
            e.position = p;
            if (p.y < KillY)
            {
                Destroy(e.gameObject);
                enemies.RemoveAt(i);
            }
        }
    }

    void Spawn(float dt)
    {
        spawnTimer -= dt;
        if (spawnTimer > 0f) return;

        float t = Mathf.InverseLerp(StartSpeed, MaxSpeed, speed);
        spawnTimer = Mathf.Lerp(StartSpawn, MinSpawn, t);

        // pick a lane different from the last so a gap always exists
        int lane;
        do { lane = Random.Range(0, Lanes.Length); } while (lane == lastLane);
        lastLane = lane;

        var color = EnemyColor();
        var car = BuildCar(color, true).transform;
        car.position = new Vector3(Lanes[lane], TopY, 0);
        enemies.Add(car);
    }

    void CheckCrash()
    {
        foreach (var e in enemies)
        {
            if (Mathf.Abs(e.position.x - player.position.x) < CarHalfW * 2f - 0.1f &&
                Mathf.Abs(e.position.y - player.position.y) < CarHalfL * 2f - 0.15f)
            {
                Crash();
                return;
            }
        }
    }

    void Crash()
    {
        state = State.Over;
        Burst(player.position, new Color(1f, 0.8f, 0.3f));
        StartCoroutine(Shake());
        StartCoroutine(EndSoon());
    }

    Color EnemyColor()
    {
        float h = Random.value;
        return Color.HSVToRGB(h, 0.55f, 0.9f);
    }

    // --- car built from simple sprite parts, pointing up (+y). Enemies rotate 180. ---
    GameObject BuildCar(Color body, bool faceDown)
    {
        var root = new GameObject("Car");
        root.transform.SetParent(transform, false);

        Part(root.transform, Art.RoundedRect(64, 112, 22, body),
            Vector3.zero, new Vector3(1f, 1.8f, 1f), 5);
        Part(root.transform, Art.RoundedRect(48, 40, 14, new Color(0.85f, 0.9f, 1f, 0.9f)),
            new Vector3(0, 0.28f, 0), new Vector3(0.72f, 0.42f, 1f), 6); // windshield
        Part(root.transform, Art.RoundedRect(48, 34, 14, new Color(0.7f, 0.78f, 0.9f, 0.85f)),
            new Vector3(0, -0.32f, 0), new Vector3(0.72f, 0.34f, 1f), 6); // rear window
        // wheels
        foreach (var w in new[] { new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                  new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f) })
            Part(root.transform, Art.Rect(new Color(0.1f, 0.1f, 0.12f)),
                new Vector3(w.x, w.y, 0), new Vector3(0.2f, 0.4f, 1f), 4);
        // headlights at the front
        Part(root.transform, Art.Circle(24, new Color(1f, 0.97f, 0.7f)),
            new Vector3(-0.28f, 0.82f, 0), Vector3.one * 0.16f, 7);
        Part(root.transform, Art.Circle(24, new Color(1f, 0.97f, 0.7f)),
            new Vector3(0.28f, 0.82f, 0), Vector3.one * 0.16f, 7);

        if (faceDown) root.transform.rotation = Quaternion.Euler(0, 0, 180);
        return root;
    }

    static Transform Part(Transform parent, Sprite sprite, Vector3 lp, Vector3 ls, int order)
    {
        var sr = new GameObject("part").AddComponent<SpriteRenderer>();
        sr.transform.SetParent(parent, false);
        sr.transform.localPosition = lp;
        sr.transform.localScale = ls;
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr.transform;
    }

    static Transform MakeSprite(Transform parent, Sprite sprite, Vector3 pos, Vector3 scale, int order)
    {
        var sr = new GameObject("sprite").AddComponent<SpriteRenderer>();
        sr.transform.SetParent(parent, false);
        sr.transform.position = pos;
        sr.transform.localScale = scale;
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr.transform;
    }

    void Burst(Vector3 pos, Color color)
    {
        for (int i = 0; i < 14; i++)
        {
            var sr = new GameObject("spark").AddComponent<SpriteRenderer>();
            sr.transform.position = pos;
            sr.transform.localScale = Vector3.one * Random.Range(0.1f, 0.24f);
            sr.sprite = Art.Circle(20, color);
            sr.sortingOrder = 10;
            StartCoroutine(Spark(sr));
        }
    }

    IEnumerator Spark(SpriteRenderer sr)
    {
        Vector2 v = Random.insideUnitCircle.normalized * Random.Range(2f, 6f);
        float life = Random.Range(0.3f, 0.6f);
        Vector3 s0 = sr.transform.localScale;
        for (float t = 0; t < 1f; t += Time.deltaTime / life)
        {
            sr.transform.position += (Vector3)(v * Time.deltaTime);
            sr.transform.localScale = s0 * (1f - t);
            yield return null;
        }
        Destroy(sr.gameObject);
    }

    IEnumerator Shake()
    {
        Vector3 home = cam.transform.position;
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.35f)
        {
            Vector2 o = Random.insideUnitCircle * (0.3f * (1f - t));
            cam.transform.position = home + new Vector3(o.x, o.y, 0);
            yield return null;
        }
        cam.transform.position = home;
    }

    IEnumerator EndSoon()
    {
        yield return new WaitForSeconds(0.7f);
        ui.ShowEndCard(Mathf.FloorToInt(distance));
    }
}
