using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Stack: a block slides back and forth, tap to drop it. The part hanging over
// the block below is sliced off and falls; miss completely and it's game over.
// Everything (camera, light, blocks, materials, UI) is created from code — the
// project ships with zero art assets.
public class Game : MonoBehaviour
{
    public static Game I { get; private set; }

    const float BlockHeight = 0.5f;
    const float BaseSize = 3f;
    const float MoveRange = 3.6f;
    const float PerfectThreshold = 0.18f;
    const float PerfectRegrow = 0.3f;
    const float StartSpeed = 2.6f;
    const float SpeedPerLevel = 0.06f;
    const float MaxSpeed = 6f;

    enum State { Playing, Over }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (I) return;
        new GameObject("Game").AddComponent<Game>();
    }

    Camera cam;
    Material blockMat;
    StackUI ui;

    readonly List<Transform> tower = new List<Transform>();

    State state;
    int score, combo;
    int hueSeed;

    // placed-top footprint
    float sizeX, sizeZ, cx, cz, topY;
    int axis; // 0 = slide along X, 1 = slide along Z

    // active moving block
    Transform mover;
    float slideT;

    float camY, camTargetY;

    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        SetupScene();
        ui = StackUI.Create();
        NewGame();
    }

    void SetupScene()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.65f);
        RenderSettings.fog = false;

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 4.6f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.13f, 0.15f, 0.22f);
        cam.transform.rotation = Quaternion.Euler(30f, 45f, 0f);

        var lightGo = new GameObject("Sun");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.97f, 0.9f);
        light.intensity = 1.05f;
        light.transform.rotation = Quaternion.Euler(48f, -30f, 0f);

        blockMat = new Material(Shader.Find("Standard"));
        blockMat.SetFloat("_Glossiness", 0f);
    }

    void NewGame()
    {
        foreach (var b in tower) if (b) Destroy(b.gameObject);
        tower.Clear();

        state = State.Playing;
        score = 0;
        combo = 0;
        hueSeed = Random.Range(0, 360);

        sizeX = sizeZ = BaseSize;
        cx = cz = 0f;
        topY = 0f;
        axis = 0;

        var baseBlock = CreateBlock(cx, topY, cz, sizeX, sizeZ, ColorFor(0));
        tower.Add(baseBlock);

        camTargetY = camY = topY;
        PlaceCamera(camY);

        ui.SetScore(0);
        ui.HideEndCard();
        SpawnMover();
    }

    void SpawnMover()
    {
        float y = topY + BlockHeight;
        var color = ColorFor(score + 1);
        if (axis == 0)
            mover = CreateBlock(-MoveRange, y, cz, sizeX, sizeZ, color);
        else
            mover = CreateBlock(cx, y, -MoveRange, sizeX, sizeZ, color);
        slideT = 0f;
    }

    void Update()
    {
        if (state == State.Playing && mover)
        {
            float speed = Mathf.Min(StartSpeed + score * SpeedPerLevel, MaxSpeed);
            slideT += speed * Time.deltaTime;
            float offset = Mathf.PingPong(slideT, MoveRange * 2f) - MoveRange;
            var p = mover.position;
            if (axis == 0) p.x = offset; else p.z = offset;
            mover.position = p;

            if (Dropped()) Place();
        }
        else if (state == State.Over && Dropped())
        {
            NewGame();
        }

        camY = Mathf.Lerp(camY, camTargetY, Time.deltaTime * 6f);
        PlaceCamera(camY);
    }

    bool Dropped()
    {
        if (Input.GetMouseButtonDown(0)) return !ui.PointerOverButton();
        return false;
    }

    void Place()
    {
        float prevPos = axis == 0 ? cx : cz;
        float prevSize = axis == 0 ? sizeX : sizeZ;
        float movePos = axis == 0 ? mover.position.x : mover.position.z;
        float delta = movePos - prevPos;
        float overlap = prevSize - Mathf.Abs(delta);

        if (overlap <= 0f)
        {
            // total miss — let the block fall and end the run
            DropBlock(mover, (axis == 0 ? Vector3.right : Vector3.forward) * Mathf.Sign(delta) * 2f);
            mover = null;
            state = State.Over;
            StartCoroutine(EndSoon());
            return;
        }

        float newSize;
        float newPos;
        bool perfect = Mathf.Abs(delta) < PerfectThreshold;
        if (perfect)
        {
            newPos = prevPos;
            newSize = Mathf.Min(prevSize + PerfectRegrow, BaseSize);
            combo++;
            ui.ShowPerfect(combo);
            Burst(mover.position, mover.GetComponent<Renderer>().material.color);
        }
        else
        {
            combo = 0;
            newSize = overlap;
            newPos = prevPos + delta * 0.5f;
            SpawnCut(prevPos, prevSize, movePos, delta);
        }

        // commit the placed block
        if (axis == 0) { cx = newPos; sizeX = newSize; }
        else { cz = newPos; sizeZ = newSize; }
        topY += BlockHeight;

        var pos = mover.position;
        if (axis == 0) pos.x = newPos; else pos.z = newPos;
        mover.position = pos;
        var sc = mover.localScale;
        if (axis == 0) sc.x = newSize; else sc.z = newSize;
        mover.localScale = sc;

        tower.Add(mover);
        StartCoroutine(Squash(mover));
        mover = null;

        score++;
        combo = perfect ? combo : 0;
        ui.SetScore(score);

        camTargetY = topY;
        axis = 1 - axis;
        SpawnMover();
    }

    void SpawnCut(float prevPos, float prevSize, float movePos, float delta)
    {
        float sign = Mathf.Sign(delta);
        float cutSize = Mathf.Abs(delta);
        float cutCenter = prevPos + sign * (prevSize * 0.5f + cutSize * 0.5f);

        float bx = cx, bz = cz, bsx = sizeX, bsz = sizeZ;
        if (axis == 0) { bx = cutCenter; bsx = cutSize; }
        else { bz = cutCenter; bsz = cutSize; }

        var cut = CreateBlock(bx, topY + BlockHeight, bz, bsx, bsz,
            mover.GetComponent<Renderer>().material.color);
        DropBlock(cut, (axis == 0 ? Vector3.right : Vector3.forward) * sign * 1.5f);
    }

    void DropBlock(Transform block, Vector3 push)
    {
        var rb = block.gameObject.AddComponent<Rigidbody>();
        rb.mass = 1f;
        rb.linearVelocity = push + Vector3.up * 0.5f;
        rb.angularVelocity = Random.insideUnitSphere * 2f;
        StartCoroutine(FadeAndKill(block, 2.2f));
    }

    Transform CreateBlock(float x, float y, float z, float sx, float sz, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.transform.position = new Vector3(x, y, z);
        go.transform.localScale = new Vector3(sx, BlockHeight, sz);
        var r = go.GetComponent<Renderer>();
        r.material = new Material(blockMat) { color = color };
        return go.transform;
    }

    Color ColorFor(int level)
    {
        float h = ((hueSeed + level * 9) % 360) / 360f;
        return Color.HSVToRGB(h, 0.5f, 0.88f);
    }

    void PlaceCamera(float focusY)
    {
        Vector3 focus = new Vector3(0f, focusY, 0f);
        cam.transform.position = focus - cam.transform.forward * 20f;
    }

    void Burst(Vector3 pos, Color color)
    {
        for (int i = 0; i < 10; i++)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(q.GetComponent<Collider>());
            q.transform.position = pos;
            q.transform.localScale = Vector3.one * Random.Range(0.08f, 0.16f);
            var r = q.GetComponent<Renderer>();
            r.material = new Material(blockMat) { color = color };
            var rb = q.AddComponent<Rigidbody>();
            rb.linearVelocity = Random.insideUnitSphere * 3f + Vector3.up * 2f;
            StartCoroutine(FadeAndKill(q.transform, 0.7f));
        }
    }

    IEnumerator Squash(Transform t)
    {
        Vector3 full = t.localScale;
        Vector3 flat = new Vector3(full.x, full.y * 0.6f, full.z);
        for (float k = 0f; k < 1f; k += Time.deltaTime / 0.14f)
        {
            t.localScale = Vector3.Lerp(flat, full, k);
            yield return null;
        }
        t.localScale = full;
    }

    IEnumerator EndSoon()
    {
        yield return new WaitForSeconds(0.9f);
        ui.ShowEndCard(score);
    }

    IEnumerator FadeAndKill(Transform t, float life)
    {
        yield return new WaitForSeconds(life * 0.6f);
        var r = t ? t.GetComponent<Renderer>() : null;
        for (float k = 0f; k < 1f && r; k += Time.deltaTime / (life * 0.4f))
        {
            var c = r.material.color;
            c.a = 1f - k;
            // Standard shader needs transparent mode to actually fade; keep it
            // simple and just shrink instead so it reads on any material setup.
            if (t) t.localScale *= 0.96f;
            yield return null;
        }
        if (t) Destroy(t.gameObject);
    }
}
