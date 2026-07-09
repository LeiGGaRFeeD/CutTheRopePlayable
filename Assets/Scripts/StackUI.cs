using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class StackUI : MonoBehaviour
{
    const string CtaUrl = "https://www.google.com";

    Font font;
    Canvas canvas;
    Text scoreText, perfectText;
    GameObject endCard;
    Image dim;
    Transform panel, ctaButton;
    RectTransform ctaRect;
    Text endScore;

    public static StackUI Create()
    {
        var go = new GameObject("UI");
        var ui = go.AddComponent<StackUI>();

        ui.canvas = go.AddComponent<Canvas>();
        ui.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(720, 1280);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();

        if (!Object.FindFirstObjectByType<EventSystem>())
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        ui.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        ui.BuildBackground();
        ui.BuildHud();
        ui.BuildEndCard();
        return ui;
    }

    void BuildBackground()
    {
        // Separate canvas in Screen-Space-Camera mode placed far behind the
        // blocks. An overlay canvas would draw on top of the 3D scene and hide
        // the tower; at plane distance 500 the cubes (~20 units away) depth-test
        // in front of it, so only the empty background shows the gradient.
        var go = new GameObject("BackgroundCanvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = Camera.main;
        canvas.planeDistance = 500f;
        canvas.sortingOrder = -100;

        var imgGo = new GameObject("Gradient");
        imgGo.transform.SetParent(go.transform, false);
        var rt = imgGo.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = imgGo.AddComponent<Image>();
        img.sprite = Gradient(new Color(0.20f, 0.24f, 0.34f), new Color(0.06f, 0.07f, 0.11f));
        img.raycastTarget = false;
    }

    void BuildHud()
    {
        scoreText = MakeText(transform, "0", 96, Color.white);
        var rt = scoreText.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0, -130);
        rt.sizeDelta = new Vector2(400, 140);

        perfectText = MakeText(transform, "", 54, new Color(1f, 0.85f, 0.35f));
        var pr = perfectText.rectTransform;
        pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f);
        pr.anchoredPosition = new Vector2(0, 220);
        pr.sizeDelta = new Vector2(600, 90);
        perfectText.gameObject.SetActive(false);
    }

    void BuildEndCard()
    {
        endCard = new GameObject("EndCard");
        endCard.transform.SetParent(transform, false);
        var rt = endCard.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        dim = endCard.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.55f);

        var panelGo = new GameObject("Panel");
        panelGo.transform.SetParent(endCard.transform, false);
        var pr = panelGo.AddComponent<RectTransform>();
        pr.sizeDelta = new Vector2(620, 520);
        pr.anchoredPosition = new Vector2(0, 40);
        panel = panelGo.transform;

        MakeText(panel, "SCORE", 40, new Color(1f, 1f, 1f, 0.7f))
            .rectTransform.anchoredPosition = new Vector2(0, 175);

        endScore = MakeText(panel, "0", 120, Color.white);
        endScore.rectTransform.anchoredPosition = new Vector2(0, 80);
        endScore.rectTransform.sizeDelta = new Vector2(620, 150);

        var btnGo = new GameObject("PlayButton");
        btnGo.transform.SetParent(panel, false);
        ctaRect = btnGo.AddComponent<RectTransform>();
        ctaRect.sizeDelta = new Vector2(440, 130);
        ctaRect.anchoredPosition = new Vector2(0, -80);
        var btnImg = btnGo.AddComponent<Image>();
        btnImg.sprite = RoundedRect(440, 130, 42, new Color(0.36f, 0.71f, 0.19f));
        var btn = btnGo.AddComponent<Button>();
        btn.onClick.AddListener(() => Application.OpenURL(CtaUrl));
        ctaButton = btnGo.transform;
        MakeText(btnGo.transform, "PLAY NOW", 52, Color.white);

        MakeText(panel, "tap anywhere to retry", 30, new Color(1f, 1f, 1f, 0.55f))
            .rectTransform.anchoredPosition = new Vector2(0, -195);

        endCard.SetActive(false);
    }

    public void SetScore(int s) => scoreText.text = s.ToString();

    public void ShowPerfect(int combo)
    {
        perfectText.text = combo > 1 ? $"PERFECT x{combo}" : "PERFECT!";
        perfectText.gameObject.SetActive(true);
        StopCoroutine(nameof(PerfectAnim));
        StartCoroutine(nameof(PerfectAnim));
    }

    public void ShowEndCard(int score)
    {
        endScore.text = score.ToString();
        endCard.SetActive(true);
        StartCoroutine(EndIn());
    }

    public void HideEndCard() => endCard.SetActive(false);

    // true when the click landed on the CTA button, so the game shouldn't also
    // treat it as a "drop"/"retry" tap
    public bool PointerOverButton()
    {
        if (!endCard.activeSelf) return false;
        return RectTransformUtility.RectangleContainsScreenPoint(ctaRect, Input.mousePosition, null);
    }

    IEnumerator PerfectAnim()
    {
        var rt = perfectText.rectTransform;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
        {
            rt.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(Mathf.Min(t, 1f) * Mathf.PI));
            var c = perfectText.color;
            c.a = 1f - Mathf.Clamp01(t - 0.5f) * 2f;
            perfectText.color = c;
            yield return null;
        }
        perfectText.gameObject.SetActive(false);
        var col = perfectText.color; col.a = 1f; perfectText.color = col;
    }

    IEnumerator EndIn()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
        {
            float e = t - 1f;
            panel.localScale = Vector3.one * (1f + 2.7f * e * e * e + 1.7f * e * e);
            yield return null;
        }
        panel.localScale = Vector3.one;
        while (endCard.activeSelf)
        {
            ctaButton.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 5f));
            yield return null;
        }
    }

    Text MakeText(Transform parent, string value, int size, Color color)
    {
        var go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = font;
        t.text = value;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var rt = t.rectTransform;
        rt.sizeDelta = new Vector2(600, size + 20);
        return t;
    }

    static Sprite Gradient(Color top, Color bottom)
    {
        const int h = 128;
        var tex = new Texture2D(4, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
        {
            var c = Color.Lerp(bottom, top, y / (float)(h - 1));
            for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, h), new Vector2(0.5f, 0.5f), 100);
    }

    static Sprite RoundedRect(int w, int h, float corner, Color color)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float hw = w * 0.5f - 1f, hh = h * 0.5f - 1f;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float dx = Mathf.Abs(x + 0.5f - w * 0.5f) - (hw - corner);
            float dy = Mathf.Abs(y + 0.5f - h * 0.5f) - (hh - corner);
            float outside = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude;
            float d = outside + Mathf.Min(Mathf.Max(dx, dy), 0f) - corner;
            var c = color; c.a *= Mathf.Clamp01(-d);
            tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
    }
}
