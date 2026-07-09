using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    const string StoreUrl = "https://www.google.com";

    Font font;
    GameObject endCard;
    Image dim;
    Transform panel;
    Transform ctaButton;
    Text endTitle, endSub;

    public static GameUI Create()
    {
        var go = new GameObject("UI");
        var ui = go.AddComponent<GameUI>();

        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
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

        var logo = ui.MakeText(go.transform, "CUT THE ROPE", 42, new Color(0.45f, 0.27f, 0.1f, 0.8f));
        var logoRect = logo.rectTransform;
        logoRect.anchorMin = logoRect.anchorMax = new Vector2(0.5f, 1f);
        logoRect.sizeDelta = new Vector2(600, 60);
        logoRect.anchoredPosition = new Vector2(0, -60);

        ui.BuildEndCard();
        return ui;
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
        dim.color = new Color(0f, 0f, 0f, 0f);

        var panelGo = new GameObject("Panel");
        panelGo.transform.SetParent(endCard.transform, false);
        var panelRect = panelGo.AddComponent<RectTransform>();
        panelRect.sizeDelta = new Vector2(660, 520);
        panelRect.anchoredPosition = new Vector2(0, 60);
        panel = panelGo.transform;

        endTitle = MakeText(panel, "", 62, Color.white);
        endTitle.rectTransform.sizeDelta = new Vector2(660, 120);
        endTitle.rectTransform.anchoredPosition = new Vector2(0, 150);

        endSub = MakeText(panel, "", 38, new Color(1f, 0.95f, 0.75f));
        endSub.rectTransform.sizeDelta = new Vector2(660, 80);
        endSub.rectTransform.anchoredPosition = new Vector2(0, 55);

        var btnGo = new GameObject("PlayButton");
        btnGo.transform.SetParent(panel, false);
        var btnRect = btnGo.AddComponent<RectTransform>();
        btnRect.sizeDelta = new Vector2(420, 130);
        btnRect.anchoredPosition = new Vector2(0, -95);
        var btnImage = btnGo.AddComponent<Image>();
        btnImage.sprite = Art.RoundedRect(420, 130, 44f, new Color(0.36f, 0.71f, 0.19f));
        var btn = btnGo.AddComponent<Button>();
        btn.onClick.AddListener(() => Application.OpenURL(StoreUrl));
        ctaButton = btnGo.transform;

        var btnText = MakeText(btnGo.transform, "PLAY NOW", 52, Color.white);
        btnText.rectTransform.sizeDelta = new Vector2(420, 130);

        endCard.SetActive(false);
    }

    public void ShowEndCard(bool win)
    {
        endTitle.text = win ? "NOM NOM NOM!" : "OM NOM IS HUNGRY!";
        endSub.text = win ? "That was tasty. Want more?" : "Feed him in the full game!";
        endCard.SetActive(true);
        StartCoroutine(EndCardIn());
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
        return t;
    }

    IEnumerator EndCardIn()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
        {
            float k = Mathf.Clamp01(t);
            dim.color = new Color(0f, 0f, 0f, 0.55f * k);
            // ease-out-back pop
            float e = k - 1f;
            panel.localScale = Vector3.one * (1f + 2.7f * e * e * e + 1.7f * e * e);
            yield return null;
        }
        panel.localScale = Vector3.one;
        dim.color = new Color(0f, 0f, 0f, 0.55f);

        while (true)
        {
            ctaButton.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 5f));
            yield return null;
        }
    }
}
