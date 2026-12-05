using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Jednotný vzhled UI celé hry: barvy, zaoblené panely, texty se stínem, tlačítka s animací.
/// Vše se vytváří kódem, takže menu i HUD vypadají stejně.
/// </summary>
public static class UIKit
{
    // paleta: tmavě lesní panely, listová zelená, sluníčková žlutá, krémová, jahodová červená, bahenní hnědá
    public static readonly Color PanelBg = new Color(0.055f, 0.11f, 0.075f, 0.78f);
    public static readonly Color PanelSolid = new Color(0.06f, 0.12f, 0.085f, 0.96f);
    public static readonly Color PanelLight = new Color(1f, 1f, 1f, 0.07f);
    public static readonly Color Leaf = new Color(0.33f, 0.72f, 0.3f);
    public static readonly Color LeafDark = new Color(0.2f, 0.48f, 0.19f);
    public static readonly Color Sun = new Color(1f, 0.82f, 0.27f);
    public static readonly Color Cream = new Color(1f, 0.97f, 0.9f);
    public static readonly Color Muted = new Color(0.78f, 0.84f, 0.78f, 0.8f);
    public static readonly Color Berry = new Color(0.95f, 0.3f, 0.32f);
    public static readonly Color Mud = new Color(0.7f, 0.5f, 0.3f);
    public static readonly Color Gold = new Color(1f, 0.8f, 0.2f);
    public static readonly Color Silver = new Color(0.8f, 0.84f, 0.88f);
    public static readonly Color Bronze = new Color(0.85f, 0.55f, 0.3f);

    static Sprite rounded, pill, circle, buttonFace, buttonOutline;
    public static Sprite Rounded => rounded != null ? rounded : rounded = MakeRounded(96, 28);
    public static Sprite Pill => pill != null ? pill : pill = MakeRounded(96, 47);
    public static Sprite Circle => circle != null ? circle : circle = MakeRounded(128, 63);
    /// Tlačítko: zaoblení 20 px a jemný přechod (nahoře světlejší).
    public static Sprite ButtonFace => buttonFace != null ? buttonFace : buttonFace = MakeRounded(96, 20, 0.16f);
    /// Tlačítko jen s obrysem (vedlejší akce).
    public static Sprite ButtonOutline => buttonOutline != null ? buttonOutline : buttonOutline = MakeRounded(96, 20, 0f, 3f);

    static Sprite coin;
    /// <summary>Mince Crowns: zlatá mince s korunkou a osmicípou hvězdou.</summary>
    public static Sprite Coin => coin != null ? coin : coin = MakeCoin(128);

    static Sprite MakeCoin(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        var px = new Color32[size * size];
        // korunka (obrys) a hvězda – v souřadnicích -1..1, osa y nahoru
        Vector2[] crown = { new Vector2(-0.46f, -0.42f), new Vector2(-0.46f, 0.08f), new Vector2(-0.23f, -0.1f), new Vector2(0f, 0.2f),
                            new Vector2(0.23f, -0.1f), new Vector2(0.46f, 0.08f), new Vector2(0.46f, -0.42f) };
        Vector2[] tips = { new Vector2(-0.46f, 0.12f), new Vector2(0f, 0.25f), new Vector2(0.46f, 0.12f) };
        var star = new Vector2[16];
        for (int i = 0; i < 16; i++)
        {
            float a = Mathf.PI / 2f + i * Mathf.PI / 8f;
            float r = i % 2 == 0 ? 0.21f : 0.09f;
            star[i] = new Vector2(Mathf.Cos(a) * r, 0.55f + Mathf.Sin(a) * r);
        }
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f) / 0.94f;
                float d = p.magnitude;
                float a = Mathf.Clamp01((1f - d) * size * 0.47f);
                Color c;
                if (d > 0.8f)
                {
                    // okraj s vroubkováním a světlem nahoře
                    float notch = Mathf.Sin(Mathf.Atan2(p.y, p.x) * 36f) * 0.04f;
                    c = Color.Lerp(new Color(0.72f, 0.48f, 0.1f), new Color(0.98f, 0.8f, 0.32f), Mathf.Clamp01(0.5f + p.y * 0.5f + notch));
                }
                else
                {
                    c = Color.Lerp(new Color(1f, 0.88f, 0.42f), new Color(0.92f, 0.64f, 0.16f), Mathf.Clamp01(d * 0.9f + (0.2f - p.y) * 0.3f));
                    bool emblem = InPoly(p, crown) || InPoly(p, star);
                    foreach (Vector2 t in tips) if ((p - t).magnitude < 0.075f) emblem = true;
                    if (p.y > -0.42f && p.y < -0.3f && Mathf.Abs(p.x) < 0.46f) emblem = true;
                    if (emblem) c = Color.Lerp(new Color(0.7f, 0.42f, 0.06f), new Color(0.86f, 0.58f, 0.14f), Mathf.Clamp01(0.5f + p.y * 0.6f));
                    if (d > 0.76f) c = Color.Lerp(c, new Color(0.65f, 0.42f, 0.08f), (d - 0.76f) / 0.04f);
                }
                c.a = a;
                px[y * size + x] = c;
            }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    static bool InPoly(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                inside = !inside;
        return inside;
    }

    public static string Money(int amount) => amount.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>Text s mincí Crowns (např. cena nebo stav účtu).</summary>
    public static PriceLabel Price(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, float fontSize, Color color)
    {
        var rt = Rect(parent, name, anchor, pivot, pos, new Vector2(420f, fontSize * 1.3f));
        var h = rt.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        h.childAlignment = pivot.x < 0.25f ? TextAnchor.MiddleLeft : pivot.x > 0.75f ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
        h.spacing = fontSize * 0.22f;
        h.childControlWidth = true; h.childControlHeight = false;
        h.childForceExpandWidth = false; h.childForceExpandHeight = false;
        var coinGo = new GameObject("Coin", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        coinGo.transform.SetParent(rt, false);
        var img = coinGo.GetComponent<Image>();
        img.sprite = Coin; img.preserveAspect = true; img.raycastTarget = false;
        var le = coinGo.GetComponent<LayoutElement>();
        le.preferredWidth = le.minWidth = fontSize * 1.05f;
        ((RectTransform)coinGo.transform).sizeDelta = new Vector2(fontSize * 1.05f, fontSize * 1.05f);
        var t = Label(rt, "Text", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(10f, fontSize * 1.3f), fontSize, color, TextAlignmentOptions.Left);
        var pl = rt.gameObject.AddComponent<PriceLabel>();
        pl.coin = img; pl.text = t;
        return pl;
    }

    static Sprite MakeRounded(int size, int radius, float gradient = 0f, float ring = 0f)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                // vzdálenost od okraje tvaru (pro obrys)
                float edge = Mathf.Min(Mathf.Min(x + 0.5f, size - x - 0.5f), Mathf.Min(y + 0.5f, size - y - 0.5f));
                float inside = (cx == x + 0.5f || cy == y + 0.5f) ? edge : radius - d;
                float a = Mathf.Clamp01(radius - d + 0.5f);
                if (ring > 0f) a *= Mathf.Clamp01(ring - inside + 0.5f);
                float shade = 1f - gradient * (1f - y / (float)(size - 1));
                byte c = (byte)(shade * 255);
                px[y * size + x] = new Color32(c, c, c, (byte)(a * 255));
            }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                             new Vector4(radius, radius, radius, radius));
    }

    public static Canvas Canvas(string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        var sc = go.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;
        EnsureEventSystem();
        return c;
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem", typeof(EventSystem));
        es.AddComponent<InputSystemUIInputModule>();
    }

    public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static void Stretch(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
    }

    public static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color, Sprite sprite = null, bool shadow = true)
    {
        var rt = Rect(parent, name, anchor, pivot, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite != null ? sprite : Rounded;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        if (shadow)
        {
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.35f);
            sh.effectDistance = new Vector2(0f, -5f);
        }
        return img;
    }

    public static TMP_Text Label(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
                                 float fontSize, Color color, TextAlignmentOptions align, FontStyles style = FontStyles.Bold, bool shadow = true)
    {
        var rt = Rect(parent, name, anchor, pivot, pos, size);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.text = "";
        if (shadow) Shadowed(t);
        return t;
    }

    /// Ostrý stín pod textem (TMP underlay bez rozmazání – text zůstane čitelný a čistý).
    public static void Shadowed(TMP_Text t, float offset = -0.9f, float alpha = 0.45f)
    {
        Material m = t.fontMaterial; // instance pro tento text
        m.EnableKeyword("UNDERLAY_ON");
        m.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, alpha));
        m.SetFloat("_UnderlayOffsetX", 0f);
        m.SetFloat("_UnderlayOffsetY", offset);
        m.SetFloat("_UnderlaySoftness", 0f);
        m.SetFloat("_UnderlayDilate", 0f);
    }

    /// <summary>Hlavní tlačítko: barevná plocha s jemným přechodem a tmavší "hranou" pod ní (3D dojem).</summary>
    public static Button Button(Transform parent, string name, string label, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
                                Color color, Color textColor, UnityAction action, float fontSize = 40f)
        => MakeButton(parent, name, label, anchor, pivot, pos, size, color, textColor, action, fontSize, false);

    /// <summary>Vedlejší tlačítko: průhledné s obrysem, při najetí se vyplní.</summary>
    public static Button SecondaryButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
                                         UnityAction action, float fontSize = 30f)
        => MakeButton(parent, name, label, anchor, pivot, pos, size, Cream, Cream, action, fontSize, true);

    static Button MakeButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
                             Color color, Color textColor, UnityAction action, float fontSize, bool outline)
    {
        const float lip = 6f;
        var rootRt = Rect(parent, name, anchor, pivot, pos, size);
        // klikací plocha přes celé tlačítko (neviditelná)
        var hit = rootRt.gameObject.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);

        Image face;
        if (outline)
        {
            var fill = Panel(rootRt, "Fill", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, new Color(1f, 1f, 1f, 0.22f), ButtonFace, false);
            face = Panel(fill.transform, "Outline", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, new Color(1f, 1f, 1f, 0.55f), ButtonOutline, false);
            face = fill;
        }
        else
        {
            var lipImg = Panel(rootRt, "Edge", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(size.x, size.y - lip),
                               Color.Lerp(color, Color.black, 0.45f), ButtonFace, true);
            face = Panel(rootRt, "Face", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(size.x, size.y - lip), color, ButtonFace, false);
            // tenká světlá linka nahoře
            Panel(face.transform, "Shine", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(size.x - 24f, 3f), new Color(1f, 1f, 1f, 0.28f), Pill, false);
        }
        var t = Label(face.transform, "Label", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), size, fontSize, textColor, TextAlignmentOptions.Center);
        t.text = label;
        t.characterSpacing = 8f;

        var b = rootRt.gameObject.AddComponent<Button>();
        b.targetGraphic = face;
        var cb = b.colors;
        cb.normalColor = outline ? new Color(1f, 1f, 1f, 0.3f) : Color.white;
        cb.highlightedColor = outline ? Color.white : new Color(1.1f, 1.1f, 1.1f);
        cb.selectedColor = cb.highlightedColor;
        cb.pressedColor = outline ? new Color(0.8f, 0.8f, 0.8f, 1f) : new Color(0.88f, 0.88f, 0.88f);
        cb.colorMultiplier = outline ? 1f : 1.1f;
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        if (action != null) b.onClick.AddListener(action);

        var fx = rootRt.gameObject.AddComponent<UIButtonFx>();
        fx.face = (RectTransform)face.transform;
        fx.travel = outline ? 0f : lip;
        return b;
    }
}

/// <summary>Tlačítko se při najetí jemně zvedne, při stisku "zamáčkne" na hranu.</summary>
public class UIButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    public RectTransform face;
    public float travel = 6f;
    public float hoverScale = 1.03f;
    bool hover, press, selected;
    Vector2 basePos;

    void Awake() { if (face != null) basePos = face.anchoredPosition; }

    public void OnPointerEnter(PointerEventData e) => hover = true;
    public void OnPointerExit(PointerEventData e) { hover = false; press = false; }
    public void OnPointerDown(PointerEventData e) => press = true;
    public void OnPointerUp(PointerEventData e) => press = false;
    public void OnSelect(BaseEventData e) => selected = true;
    public void OnDeselect(BaseEventData e) => selected = false;

    void Update()
    {
        float k = 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime);
        bool hi = hover || selected;
        float s = Mathf.Lerp(transform.localScale.x, press ? 1f : (hi ? hoverScale : 1f), k);
        transform.localScale = new Vector3(s, s, 1f);
        if (face != null)
        {
            float y = press ? -travel : (hi ? 2f : 0f);
            face.anchoredPosition = Vector2.Lerp(face.anchoredPosition, basePos + new Vector2(0f, y), k);
        }
    }
}

/// <summary>Krátké "pružné" zvětšení prvku (např. při změně čísla).</summary>
public class UIPunch : MonoBehaviour
{
    float amount;
    public void Punch(float strength = 0.35f) => amount = strength;

    void Update()
    {
        amount = Mathf.MoveTowards(amount, 0f, Time.unscaledDeltaTime * 1.6f);
        float s = 1f + amount * amount * 2.5f;
        transform.localScale = new Vector3(s, s, 1f);
    }
}

/// <summary>Plynulý nájezd panelu (průhlednost + zvětšení) po zapnutí.</summary>
[RequireComponent(typeof(CanvasGroup))]
public class UIAppear : MonoBehaviour
{
    public float duration = 0.35f;
    public Vector2 slideFrom = Vector2.zero;
    float t;
    CanvasGroup g;
    RectTransform rt;
    Vector2 basePos;
    bool init;

    void OnEnable()
    {
        g = GetComponent<CanvasGroup>();
        rt = (RectTransform)transform;
        if (!init) { basePos = rt.anchoredPosition; init = true; }
        t = 0f;
        Apply();
    }

    void Update()
    {
        if (t >= 1f) return;
        t = Mathf.Min(1f, t + Time.unscaledDeltaTime / duration);
        Apply();
    }

    void Apply()
    {
        float e = 1f - Mathf.Pow(1f - t, 3f);
        g.alpha = e;
        float s = Mathf.Lerp(0.92f, 1f, e);
        transform.localScale = new Vector3(s, s, 1f);
        rt.anchoredPosition = basePos + slideFrom * (1f - e);
    }
}

/// <summary>Mince + částka (Crowns), případně jen text bez mince.</summary>
public class PriceLabel : MonoBehaviour
{
    public Image coin;
    public TMP_Text text;

    public void Set(int amount, string prefix = "", string suffix = "")
    {
        if (coin != null) coin.gameObject.SetActive(true);
        if (text != null) text.text = prefix + UIKit.Money(amount) + suffix;
    }

    public void SetText(string value)
    {
        if (coin != null) coin.gameObject.SetActive(false);
        if (text != null) text.text = value;
    }
}
