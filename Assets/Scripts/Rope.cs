using UnityEngine;

// The rope is a DistanceJoint2D under the hood; the visible line is a bezier
// that sags depending on how much slack the joint currently has.
public class Rope : MonoBehaviour
{
    const int Samples = 16;

    public bool Alive { get; private set; } = true;
    public Vector2 Midpoint => points[Samples / 2];

    Vector2 anchor;
    Candy candy;
    DistanceJoint2D joint;
    LineRenderer line;
    float restLength;
    readonly Vector3[] points = new Vector3[Samples];

    public static Rope Create(Transform parent, Vector2 anchor, Candy candy)
    {
        var go = new GameObject("Rope");
        go.transform.SetParent(parent, false);
        var rope = go.AddComponent<Rope>();
        rope.anchor = anchor;
        rope.candy = candy;
        rope.restLength = Vector2.Distance(anchor, candy.transform.position) + 0.15f;

        rope.joint = candy.Body.gameObject.AddComponent<DistanceJoint2D>();
        rope.joint.autoConfigureConnectedAnchor = false;
        rope.joint.autoConfigureDistance = false;
        rope.joint.connectedAnchor = anchor;
        rope.joint.distance = rope.restLength;
        rope.joint.maxDistanceOnly = true;

        rope.line = go.AddComponent<LineRenderer>();
        rope.line.material = Game.I.SpriteMat;
        rope.line.positionCount = Samples;
        rope.line.startWidth = rope.line.endWidth = 0.08f;
        rope.line.numCapVertices = 4;
        rope.line.numCornerVertices = 4;
        rope.line.startColor = rope.line.endColor = Game.RopeColor;
        rope.line.sortingOrder = 2;

        var pin = new GameObject("Pin").AddComponent<SpriteRenderer>();
        pin.transform.SetParent(parent, false); // pins stay when the rope goes
        pin.transform.position = anchor;
        pin.transform.localScale = Vector3.one * 0.34f;
        pin.sprite = Art.Circle(64, new Color(0.5f, 0.32f, 0.16f), new Color(0.36f, 0.22f, 0.1f), 0.25f);
        pin.sortingOrder = 3;

        rope.UpdateCurve();
        return rope;
    }

    void LateUpdate()
    {
        if (Alive) UpdateCurve();
    }

    void UpdateCurve()
    {
        Vector2 a = anchor;
        Vector2 b = candy ? (Vector2)candy.transform.position : a;
        float slack = Mathf.Max(0f, restLength - Vector2.Distance(a, b));
        Vector2 mid = (a + b) * 0.5f + Vector2.down * (slack * 0.7f);
        for (int i = 0; i < Samples; i++)
        {
            float t = i / (float)(Samples - 1);
            points[i] = Vector2.Lerp(Vector2.Lerp(a, mid, t), Vector2.Lerp(mid, b, t), t);
        }
        line.SetPositions(points);
    }

    public bool TryCut(Vector2 from, Vector2 to)
    {
        for (int i = 0; i < Samples - 1; i++)
        {
            if (SegmentsCross(from, to, points[i], points[i + 1]))
            {
                Vector2 hit = (points[i] + points[i + 1]) * 0.5f;
                Alive = false;
                Destroy(joint);
                Destroy(gameObject);
                Game.I.OnRopeCut(hit);
                return true;
            }
        }
        return false;
    }

    // silent removal, used when the candy is already eaten
    public void Release()
    {
        Alive = false;
        if (joint) Destroy(joint);
        Destroy(gameObject);
    }

    static bool SegmentsCross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        float d1 = Cross(c, d, a);
        float d2 = Cross(c, d, b);
        float d3 = Cross(a, b, c);
        float d4 = Cross(a, b, d);
        return d1 * d2 < 0f && d3 * d4 < 0f;
    }

    static float Cross(Vector2 a, Vector2 b, Vector2 p)
    {
        return (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
    }
}
