using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Main menu: home (selected turtle + selected track + PLAY), garage (characters, skins, upgrades)
/// and track selection. Built in code in the game style (UIKit); 3D preview of the selected turtle on the left.
/// Data for characters, skins and tracks: Resources/TurtleCatalog. Currency: Crowns.
/// </summary>
public class MainMenu : MonoBehaviour
{
    public string firstTrackScene = "Track01_Nature";
    public string firstTrackId = "Track01";

    [Header("Modern menu")]
    public bool modernUI = true;
    [Tooltip("Preview model used when the catalog is missing.")]
    public GameObject previewModel;
    public GameObject[] decor;
    public Color skyColor = new Color(0.62f, 0.8f, 0.84f);

    [Header("Legacy hand-made UI (optional)")]
    public TMP_Text pointsText;
    public TMP_Text bestTimeText;

    TurtleCatalog cat;
    string viewChar, viewSkin;
    GameObject previewInstance;

    RectTransform homeScreen, garageScreen, trackScreen;
    PriceLabel wallet;
    TMP_Text toast;
    CanvasGroup toastGroup;
    float toastTimer;

    // home
    TMP_Text homeTurtleName, homeTrackName, homeTrackInfo;
    readonly List<Image[]> homeBars = new List<Image[]>();

    // garage
    readonly List<(Image bg, Image outline, PriceLabel status)> charCards = new List<(Image, Image, PriceLabel)>();
    TMP_Text charName, charDesc, charAbility;
    readonly List<Image[]> statBars = new List<Image[]>();
    readonly List<TMP_Text> statValues = new List<TMP_Text>();
    readonly List<(Button button, PriceLabel price)> statButtons = new List<(Button, PriceLabel)>();
    readonly List<(Image ring, Image dot, PriceLabel price)> skinSwatches = new List<(Image, Image, PriceLabel)>();
    (Button button, PriceLabel price) garagePrimary;

    // tracks
    readonly List<(TMP_Text status, Button action, PriceLabel label, Image outline)> trackCards = new List<(TMP_Text, Button, PriceLabel, Image)>();

    static readonly string[] StatNames = { "SPEED", "JUMP", "EFFECTS" };
    static readonly string[] StatShort = { "SPD", "JMP", "FX" };

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        cat = TurtleCatalog.Load();
        viewChar = ProgressManager.SelectedCharacter;
        viewSkin = ProgressManager.SelectedSkin;
        if (cat != null)
        {
            if (!cat.GetCharacter(viewChar).Owned) { viewChar = cat.characters[0].id; ProgressManager.SelectedCharacter = viewChar; }
            if (!cat.skins[cat.SkinIndex(viewSkin)].Owned) { viewSkin = cat.skins[0].id; ProgressManager.SelectedSkin = viewSkin; }
        }

        if (modernUI)
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                c.enabled = false;
                var gr = c.GetComponent<GraphicRaycaster>();
                if (gr != null) gr.enabled = false;
            }
            BuildScene();
            BuildUI();
            ShowScreen(homeScreen);
        }
        RefreshAll();
    }

    void Update()
    {
        if (toastGroup == null) return;
        toastTimer -= Time.unscaledDeltaTime;
        toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, toastTimer > 0f ? 1f : 0f, Time.unscaledDeltaTime * 4f);
    }

    // ====================================================================== actions
    TurtleCatalog.Track SelectedTrack()
    {
        if (cat == null) return null;
        var t = cat.GetTrack(ProgressManager.SelectedTrack);
        if (t == null || !t.Unlocked || !t.Available) t = cat.tracks[0];
        return t;
    }

    public void Play()
    {
        var t = SelectedTrack();
        if (t == null) { SceneManager.LoadScene(firstTrackScene); return; }
        ProgressManager.SelectedTrack = t.id;
        SceneManager.LoadScene(t.sceneName);
    }

    public void ResetProgress()
    {
        ProgressManager.ResetAll();
        viewChar = ProgressManager.SelectedCharacter;
        viewSkin = ProgressManager.SelectedSkin;
        RefreshAll();
        UpdatePreview();
        Toast("Progress reset");
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Toast(string msg) { if (toast != null) { toast.text = msg; toastTimer = 2f; } }

    void ShowScreen(RectTransform screen)
    {
        foreach (var s in new[] { homeScreen, garageScreen, trackScreen })
            if (s != null) s.gameObject.SetActive(s == screen);
        if (screen == homeScreen)
        {
            // back on home: preview shows the selected (owned) turtle
            viewChar = ProgressManager.SelectedCharacter;
            viewSkin = ProgressManager.SelectedSkin;
            UpdatePreview();
        }
        if (previewInstance != null) previewInstance.SetActive(screen != trackScreen);
        RefreshAll();
    }

    void SelectCharacter(int i)
    {
        viewChar = cat.characters[i].id;
        if (cat.characters[i].Owned) ProgressManager.SelectedCharacter = viewChar;
        UpdatePreview();
        RefreshAll();
    }

    void SelectSkin(int i)
    {
        var skin = cat.skins[i];
        if (!skin.Owned)
        {
            if (!ProgressManager.BuySkin(skin.id, skin.price)) { Toast($"You need {UIKit.Money(skin.price)} Crowns"); return; }
            Toast($"{skin.displayName} skin unlocked!");
        }
        viewSkin = skin.id;
        ProgressManager.SelectedSkin = skin.id;
        UpdatePreview();
        RefreshAll();
    }

    void UpgradeStat(int statIndex)
    {
        var ch = cat.GetCharacter(viewChar);
        string stat = TurtleCatalog.StatIds[statIndex];
        int lvl = ProgressManager.GetLevel(ch.id, stat);
        int cost = ch.UpgradeCost(lvl);
        if (cost < 0 || !ch.Owned) return;
        if (!ProgressManager.Upgrade(ch.id, stat, cost, TurtleCatalog.MaxLevel)) { Toast($"You need {UIKit.Money(cost)} Crowns"); return; }
        Toast($"{StatNames[statIndex]} upgraded!");
        RefreshAll();
    }

    void GaragePrimary()
    {
        var ch = cat.GetCharacter(viewChar);
        if (!ch.Owned)
        {
            if (!ProgressManager.BuyCharacter(ch.id, ch.price)) { Toast($"You need {UIKit.Money(ch.price)} Crowns"); return; }
            ProgressManager.SelectedCharacter = ch.id;
            Toast($"{ch.displayName} turtle unlocked!");
            RefreshAll();
            return;
        }
        ProgressManager.SelectedCharacter = ch.id;
        ShowScreen(homeScreen);
    }

    void TrackAction(int i)
    {
        var t = cat.tracks[i];
        if (!t.Available) return;
        if (!t.Unlocked)
        {
            if (!t.RequirementMet) return;
            if (!ProgressManager.TrySpendPoints(t.price)) { Toast($"You need {UIKit.Money(t.price)} Crowns"); return; }
            ProgressManager.UnlockTrack(t.id);
            Toast($"{t.displayName} unlocked!");
        }
        ProgressManager.SelectedTrack = t.id;
        RefreshAll();
    }

    // ====================================================================== refresh
    static string PlaceText(int place) => place <= 0 ? "—" : RaceHUD.Ordinal(place);

    void FillBars(Image[] bars, int level)
    {
        for (int k = 0; k < bars.Length; k++) bars[k].color = k < level ? UIKit.Sun : new Color(1f, 1f, 1f, 0.14f);
    }

    void RefreshAll()
    {
        if (pointsText != null) pointsText.text = $"Crowns: {ProgressManager.TotalPoints}";
        if (bestTimeText != null) { float b = ProgressManager.GetBestTime(firstTrackId); bestTimeText.text = b < 0f ? "—" : RaceHUD.FormatTime(b); }
        if (wallet != null) wallet.Set(ProgressManager.TotalPoints);
        if (cat == null || !modernUI) return;

        // ---- home ----
        var sel = cat.GetCharacter(ProgressManager.SelectedCharacter);
        var selSkin = cat.skins[cat.SkinIndex(ProgressManager.SelectedSkin)];
        if (homeTurtleName != null) homeTurtleName.text = $"{sel.displayName.ToUpper()} <color=#C8D6C8><size=70%>· {selSkin.displayName.ToUpper()}</size></color>";
        for (int s = 0; s < homeBars.Count; s++) FillBars(homeBars[s], ProgressManager.GetLevel(sel.id, TurtleCatalog.StatIds[s]));
        var tr = SelectedTrack();
        if (homeTrackName != null && tr != null)
        {
            homeTrackName.text = tr.displayName.ToUpper();
            float bt = ProgressManager.GetBestTime(tr.id);
            homeTrackInfo.text = $"Best <b>{(bt < 0f ? "—" : RaceHUD.FormatTime(bt))}</b>   ·   Best place <b>{PlaceText(ProgressManager.GetBestPlace(tr.id))}</b>";
        }

        // ---- garage ----
        var ch = cat.GetCharacter(viewChar);
        for (int i = 0; i < charCards.Count && i < cat.characters.Count; i++)
        {
            var c = cat.characters[i];
            bool viewing = c.id == viewChar;
            charCards[i].bg.color = viewing ? new Color(UIKit.Leaf.r, UIKit.Leaf.g, UIKit.Leaf.b, 0.4f) : UIKit.PanelLight;
            charCards[i].outline.enabled = viewing;
            if (c.Owned) charCards[i].status.SetText(c.id == ProgressManager.SelectedCharacter ? "<color=#9CFF6A>SELECTED</color>" : "OWNED");
            else charCards[i].status.Set(c.price);
        }
        if (charName != null) charName.text = ch.displayName.ToUpper() + " TURTLE";
        if (charDesc != null) charDesc.text = ch.description;
        if (charAbility != null) charAbility.text = string.IsNullOrEmpty(ch.ability) ? "" : "SPECIAL: " + ch.ability.ToUpper();

        for (int s = 0; s < statBars.Count; s++)
        {
            int lvl = ProgressManager.GetLevel(ch.id, TurtleCatalog.StatIds[s]);
            FillBars(statBars[s], lvl);
            statValues[s].text = StatValue(ch, s, lvl);
            int cost = ch.UpgradeCost(lvl);
            var (b, price) = statButtons[s];
            if (cost < 0) { price.SetText("MAX"); b.interactable = false; }
            else { price.Set(cost, "+ "); b.interactable = ch.Owned && ProgressManager.TotalPoints >= cost; }
        }

        for (int i = 0; i < skinSwatches.Count && i < cat.skins.Count; i++)
        {
            var sk = cat.skins[i];
            skinSwatches[i].ring.color = sk.id == viewSkin ? UIKit.Sun : new Color(1f, 1f, 1f, 0.15f);
            skinSwatches[i].dot.color = sk.Owned ? sk.swatch : Color.Lerp(sk.swatch, Color.gray, 0.6f);
            if (sk.Owned) skinSwatches[i].price.SetText(sk.displayName.ToUpper());
            else skinSwatches[i].price.Set(sk.price);
        }

        if (garagePrimary.price != null)
        {
            if (ch.Owned) garagePrimary.price.SetText("DONE");
            else garagePrimary.price.Set(ch.price, "BUY  ");
        }

        // ---- tracks ----
        string selTrack = tr != null ? tr.id : "";
        for (int i = 0; i < trackCards.Count && i < cat.tracks.Count; i++)
        {
            var t = cat.tracks[i];
            var (status, action, label, outline) = trackCards[i];
            float tb = ProgressManager.GetBestTime(t.id);
            outline.enabled = t.id == selTrack;
            if (!t.Available)
            {
                status.text = "This track is still being built.";
                label.SetText("COMING SOON"); action.interactable = false;
            }
            else if (t.Unlocked)
            {
                status.text = $"Best time  <b>{(tb < 0f ? "—" : RaceHUD.FormatTime(tb))}</b>\nBest place  <b>{PlaceText(ProgressManager.GetBestPlace(t.id))}</b>\nWins  <b>{ProgressManager.GetWins(t.id)}</b>";
                bool isSel = t.id == selTrack;
                label.SetText(isSel ? "SELECTED" : "SELECT");
                action.interactable = !isSel;
            }
            else
            {
                var req = cat.GetTrack(t.requiresWinOn);
                string reqName = req != null ? req.displayName : t.requiresWinOn;
                status.text = t.RequirementMet ? "Requirement met – unlock it!" : $"Win <b>{reqName}</b> first";
                if (t.RequirementMet) label.Set(t.price, "UNLOCK  "); else label.SetText("LOCKED");
                action.interactable = t.RequirementMet && ProgressManager.TotalPoints >= t.price;
            }
        }
    }

    static string StatValue(TurtleCatalog.Character ch, int s, int lvl)
    {
        switch (s)
        {
            case 0: return $"{ch.SpeedAt(lvl) * 3.6f:0} km/h";
            case 1: { float v = ch.JumpAt(lvl); return $"{v * v / (2f * 9.81f):0.0} m high"; }
            default:
            {
                float mud = 1.2f * ch.SlowAt(lvl);
                return $"berry {1.5f * ch.BoostAt(lvl):0.0} s · " + (mud <= 0.01f ? "<color=#9CFF6A>mud immune</color>" : $"mud {mud:0.0} s");
            }
        }
    }

    // ====================================================================== 3D preview
    void BuildScene()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = skyColor;
        cam.transform.SetPositionAndRotation(new Vector3(1.9f, 1.25f, -3.4f), Quaternion.Euler(12f, -18f, 0f));
        cam.fieldOfView = 40f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = skyColor;
        RenderSettings.fogStartDistance = 6f;
        RenderSettings.fogEndDistance = 28f;

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        Material grass = new Material(lit) { color = new Color(0.36f, 0.6f, 0.26f) };
        Material soil = new Material(lit) { color = new Color(0.42f, 0.3f, 0.18f) };

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.transform.position = new Vector3(0f, -0.35f, 6f);
        ground.transform.localScale = new Vector3(6f, 1f, 6f);
        ground.GetComponent<Renderer>().sharedMaterial = grass;
        var podium = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        podium.transform.position = new Vector3(0f, -0.22f, 0f);
        podium.transform.localScale = new Vector3(2.6f, 0.2f, 2.6f);
        podium.GetComponent<Renderer>().sharedMaterial = soil;
        var top = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        top.transform.position = new Vector3(0f, -0.005f, 0f);
        top.transform.localScale = new Vector3(2.5f, 0.012f, 2.5f);
        top.GetComponent<Renderer>().sharedMaterial = grass;

        UpdatePreview();

        if (decor != null && decor.Length > 0)
        {
            var rng = new System.Random(4);
            Vector3[] spots =
            {
                new Vector3(-1.9f, -0.35f, 1.2f), new Vector3(-2.6f, -0.35f, 3.5f), new Vector3(1.6f, -0.35f, 2.6f),
                new Vector3(-0.8f, -0.35f, 4.5f), new Vector3(3.2f, -0.35f, 5.5f), new Vector3(-4f, -0.35f, 6.5f),
                new Vector3(1.2f, -0.35f, 7.5f), new Vector3(-1.6f, -0.35f, -0.6f), new Vector3(1.4f, -0.35f, 0.9f),
            };
            for (int i = 0; i < spots.Length; i++)
            {
                GameObject d = decor[i % decor.Length];
                if (d == null) continue;
                var go = Instantiate(d, spots[i], Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f) * d.transform.rotation);
                go.transform.localScale = d.transform.localScale * (0.7f + (float)rng.NextDouble() * 0.6f);
            }
        }
    }

    void UpdatePreview()
    {
        GameObject model = previewModel;
        if (cat != null)
        {
            var m = cat.Model(cat.GetCharacter(viewChar), viewSkin);
            if (m != null) model = m;
        }
        if (model == null) return;
        Quaternion rot = previewInstance != null ? previewInstance.transform.rotation : Quaternion.Euler(0f, 150f, 0f);
        bool active = previewInstance == null || previewInstance.activeSelf;
        if (previewInstance != null) Destroy(previewInstance);
        previewInstance = Instantiate(model, new Vector3(0f, 0.01f, 0f), rot);
        previewInstance.transform.localScale = Vector3.one * 1.15f;
        previewInstance.AddComponent<MenuTurtle>();
        previewInstance.SetActive(active);
    }

    // ====================================================================== UI
    void BuildUI()
    {
        Canvas canvas = UIKit.Canvas("MenuUI", 5);
        Transform root = canvas.transform;

        var chip = UIKit.Panel(root, "Wallet", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -34f), new Vector2(270f, 68f), UIKit.PanelBg, UIKit.Pill);
        wallet = UIKit.Price(chip.transform, "Amount", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, 32f, UIKit.Cream);

        homeScreen = BuildHome(root);
        garageScreen = cat != null ? BuildGarage(root) : null;
        trackScreen = cat != null ? BuildTracks(root) : null;

        // hlášky vlevo dole (nad nápovědou ovládání) – mimo panely menu vpravo
        var toastImg = UIKit.Panel(root, "Toast", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 90f), new Vector2(640f, 76f), UIKit.PanelSolid, UIKit.Pill);
        toastGroup = toastImg.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        toastGroup.blocksRaycasts = false;
        toast = UIKit.Label(toastImg.transform, "Text", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 70f), 30f, UIKit.Sun, TextAlignmentOptions.Center);
    }

    RectTransform MakeScreen(Transform root, string name, Vector2 slide)
    {
        var rt = UIKit.Rect(root, name, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        UIKit.Stretch(rt);
        rt.gameObject.AddComponent<CanvasGroup>();
        rt.gameObject.AddComponent<UIAppear>().slideFrom = slide;
        return rt;
    }

    /// Text tlačítka nahradí štítkem s mincí (pro ceny).
    static PriceLabel PriceButtonLabel(Button b, float fontSize, Color color)
    {
        var old = b.GetComponentInChildren<TMP_Text>();
        Transform face = old.transform.parent;
        old.gameObject.SetActive(false);
        return UIKit.Price(face, "Price", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), fontSize, color);
    }

    Image[] MiniBars(Transform parent, Vector2 pos, float segW, float segH, float gap)
    {
        var bars = new Image[TurtleCatalog.MaxLevel];
        for (int k = 0; k < bars.Length; k++)
            bars[k] = UIKit.Panel(parent, "Seg" + k, new Vector2(0f, 1f), new Vector2(0f, 0.5f), pos + new Vector2(k * (segW + gap), 0f), new Vector2(segW, segH), Color.white, UIKit.Pill, false);
        return bars;
    }

    RectTransform BuildHome(Transform root)
    {
        var scr = MakeScreen(root, "HomeScreen", new Vector2(80f, 0f));
        var R = new Vector2(1f, 0.5f); var T = new Vector2(0.5f, 1f); var TL = new Vector2(0f, 1f);
        var panel = UIKit.Panel(scr, "Panel", R, R, new Vector2(-80f, -20f), new Vector2(660f, 920f), UIKit.PanelBg).transform;

        var t1 = UIKit.Label(panel, "Title1", T, T, new Vector2(0f, -36f), new Vector2(620f, 112f), 108f, UIKit.Sun, TextAlignmentOptions.Center);
        t1.text = "TURTLE"; t1.characterSpacing = 6f; t1.outlineWidth = 0.08f; t1.outlineColor = new Color32(40, 60, 20, 255);
        var t2 = UIKit.Label(panel, "Title2", T, T, new Vector2(0f, -136f), new Vector2(620f, 112f), 108f, UIKit.Cream, TextAlignmentOptions.Center);
        t2.text = "RUSH"; t2.characterSpacing = 18f; t2.outlineWidth = 0.08f; t2.outlineColor = new Color32(40, 60, 20, 255);
        var sub = UIKit.Label(panel, "Subtitle", T, T, new Vector2(0f, -252f), new Vector2(620f, 36f), 26f, UIKit.Muted, TextAlignmentOptions.Center, FontStyles.Normal);
        sub.text = "TURTLE COMPANY · 2026";
        sub.characterSpacing = 8f;

        // vybraná želva
        var tb = UIKit.Panel(panel, "TurtleBox", T, T, new Vector2(0f, -306f), new Vector2(580f, 176f), UIKit.PanelLight, UIKit.Rounded, false).transform;
        var tl = UIKit.Label(tb, "Label", TL, TL, new Vector2(22f, -14f), new Vector2(300f, 26f), 20f, UIKit.Sun, TextAlignmentOptions.Left);
        tl.text = "YOUR TURTLE"; tl.characterSpacing = 8f;
        homeTurtleName = UIKit.Label(tb, "Name", TL, TL, new Vector2(22f, -42f), new Vector2(380f, 44f), 34f, UIKit.Cream, TextAlignmentOptions.Left);
        for (int s = 0; s < 3; s++)
        {
            var l = UIKit.Label(tb, "Stat" + s, TL, new Vector2(0f, 0.5f), new Vector2(22f, -112f - s * 0f), new Vector2(60f, 24f), 18f, UIKit.Muted, TextAlignmentOptions.Left);
            l.rectTransform.anchoredPosition = new Vector2(22f + s * 124f, -118f);
            l.text = StatShort[s];
            homeBars.Add(MiniBars(tb, new Vector2(22f + s * 124f, -146f), 16f, 10f, 4f));
        }
        UIKit.SecondaryButton(tb, "Garage", "GARAGE", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(170f, 64f), () => ShowScreen(garageScreen), 24f);

        // vybraná trať
        var trb = UIKit.Panel(panel, "TrackBox", T, T, new Vector2(0f, -498f), new Vector2(580f, 128f), UIKit.PanelLight, UIKit.Rounded, false).transform;
        var trl = UIKit.Label(trb, "Label", TL, TL, new Vector2(22f, -14f), new Vector2(300f, 26f), 20f, UIKit.Sun, TextAlignmentOptions.Left);
        trl.text = "TRACK"; trl.characterSpacing = 8f;
        homeTrackName = UIKit.Label(trb, "Name", TL, TL, new Vector2(22f, -42f), new Vector2(380f, 40f), 32f, UIKit.Cream, TextAlignmentOptions.Left);
        homeTrackInfo = UIKit.Label(trb, "Info", TL, TL, new Vector2(22f, -86f), new Vector2(380f, 28f), 20f, UIKit.Muted, TextAlignmentOptions.Left, FontStyles.Normal);
        UIKit.SecondaryButton(trb, "Tracks", "TRACKS", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(170f, 64f), () => ShowScreen(trackScreen), 24f);

        var play = UIKit.Button(panel, "PlayButton", "PLAY", T, T, new Vector2(0f, -656f), new Vector2(580f, 124f), UIKit.Leaf, Color.white, Play, 56f);
        UIKit.SecondaryButton(panel, "ResetButton", "RESET", new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(-8f, 40f), new Vector2(282f, 72f), ResetProgress, 26f);
        UIKit.SecondaryButton(panel, "QuitButton", "QUIT", new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(8f, 40f), new Vector2(282f, 72f), Quit, 26f);

        var hint = UIKit.Label(scr, "Controls", Vector2.zero, Vector2.zero, new Vector2(40f, 34f), new Vector2(1100f, 34f), 24f, UIKit.Cream, TextAlignmentOptions.Left, FontStyles.Normal);
        hint.text = "<color=#FFD233>W/S</color> throttle & brake   <color=#FFD233>A/D</color> steer   <color=#FFD233>SPACE</color> jump   <color=#FFD233>R</color> back to track";

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(play.gameObject);
        return scr;
    }

    RectTransform BuildGarage(Transform root)
    {
        var scr = MakeScreen(root, "GarageScreen", new Vector2(80f, 0f));
        var R = new Vector2(1f, 0.5f); var TL = new Vector2(0f, 1f);
        var panel = UIKit.Panel(scr, "Panel", R, R, new Vector2(-60f, -20f), new Vector2(860f, 950f), UIKit.PanelBg).transform;

        var title = UIKit.Label(panel, "Title", TL, TL, new Vector2(40f, -28f), new Vector2(500f, 70f), 56f, UIKit.Sun, TextAlignmentOptions.Left);
        title.text = "GARAGE"; title.characterSpacing = 10f;

        for (int i = 0; i < cat.characters.Count && i < 3; i++)
        {
            int idx = i;
            var c = cat.characters[i];
            var card = UIKit.Panel(panel, "Char_" + c.id, TL, TL, new Vector2(40f + i * 264f, -112f), new Vector2(250f, 104f), UIKit.PanelLight, UIKit.Rounded, false);
            card.raycastTarget = true;
            var outline = UIKit.Panel(card.transform, "Outline", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(250f, 104f), UIKit.Sun, UIKit.ButtonOutline, false);
            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card;
            btn.onClick.AddListener(() => SelectCharacter(idx));
            card.gameObject.AddComponent<UIButtonFx>().travel = 0f;
            var n = UIKit.Label(card.transform, "Name", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(230f, 40f), 32f, UIKit.Cream, TextAlignmentOptions.Center);
            n.text = c.displayName.ToUpper();
            var st = UIKit.Price(card.transform, "Status", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), 22f, UIKit.Muted);
            charCards.Add((card, outline, st));
        }

        charName = UIKit.Label(panel, "CharName", TL, TL, new Vector2(40f, -240f), new Vector2(780f, 46f), 36f, UIKit.Cream, TextAlignmentOptions.Left);
        charDesc = UIKit.Label(panel, "CharDesc", TL, TL, new Vector2(40f, -290f), new Vector2(780f, 70f), 24f, UIKit.Muted, TextAlignmentOptions.TopLeft, FontStyles.Normal);
        charDesc.textWrappingMode = TextWrappingModes.Normal;
        charAbility = UIKit.Label(panel, "Ability", TL, TL, new Vector2(40f, -364f), new Vector2(780f, 32f), 22f, new Color(0.62f, 0.95f, 0.45f), TextAlignmentOptions.Left);
        charAbility.characterSpacing = 3f;

        for (int s = 0; s < 3; s++)
        {
            int si = s;
            float y = -414f - s * 86f;
            var row = UIKit.Panel(panel, "Stat_" + StatNames[s], TL, TL, new Vector2(40f, y), new Vector2(780f, 74f), UIKit.PanelLight, UIKit.Rounded, false).transform;
            var l = UIKit.Label(row, "Label", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 12f), new Vector2(200f, 30f), 24f, UIKit.Sun, TextAlignmentOptions.Left);
            l.text = StatNames[s]; l.characterSpacing = 6f;
            var val = UIKit.Label(row, "Value", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, -16f), new Vector2(310f, 26f), 19f, UIKit.Cream, TextAlignmentOptions.Left, FontStyles.Normal);
            statValues.Add(val);
            var bars = new Image[TurtleCatalog.MaxLevel];
            for (int k = 0; k < bars.Length; k++)
                bars[k] = UIKit.Panel(row, "Seg" + k, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(340f + k * 44f, 0f), new Vector2(38f, 16f), Color.white, UIKit.Pill, false);
            statBars.Add(bars);
            var b = UIKit.Button(row, "Upgrade", "", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(170f, 58f), UIKit.Leaf, Color.white, () => UpgradeStat(si), 24f);
            statButtons.Add((b, PriceButtonLabel(b, 24f, Color.white)));
        }

        // barvy – odsazené od vlastností
        var sl = UIKit.Label(panel, "SkinLabel", TL, TL, new Vector2(40f, -690f), new Vector2(300f, 30f), 24f, UIKit.Sun, TextAlignmentOptions.Left);
        sl.text = "COLOUR"; sl.characterSpacing = 6f;
        for (int i = 0; i < cat.skins.Count && i < 3; i++)
        {
            int idx = i;
            float x = 40f + i * 262f;
            var ring = UIKit.Panel(panel, "Skin_" + cat.skins[i].id, TL, TL, new Vector2(x, -730f), new Vector2(68f, 68f), UIKit.Sun, UIKit.Circle, false);
            ring.raycastTarget = true;
            var dot = UIKit.Panel(ring.transform, "Dot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f), cat.skins[i].swatch, UIKit.Circle, false);
            var b = ring.gameObject.AddComponent<Button>();
            b.targetGraphic = dot;
            b.onClick.AddListener(() => SelectSkin(idx));
            ring.gameObject.AddComponent<UIButtonFx>().travel = 0f;
            var price = UIKit.Price(panel, "SkinPrice" + i, TL, new Vector2(0f, 0.5f), new Vector2(x + 80f, -764f), 22f, UIKit.Cream);
            skinSwatches.Add((ring, dot, price));
        }

        UIKit.SecondaryButton(panel, "Back", "BACK", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 36f), new Vector2(240f, 84f), () => ShowScreen(homeScreen), 30f);
        var primary = UIKit.Button(panel, "Primary", "", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 36f), new Vector2(440f, 92f), UIKit.Leaf, Color.white, GaragePrimary, 34f);
        garagePrimary = (primary, PriceButtonLabel(primary, 34f, Color.white));
        return scr;
    }

    RectTransform BuildTracks(Transform root)
    {
        var scr = MakeScreen(root, "TrackScreen", new Vector2(0f, -60f));
        var dim = scr.gameObject.AddComponent<Image>();
        dim.color = new Color(0.02f, 0.05f, 0.03f, 0.45f);

        var title = UIKit.Label(scr, "Title", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(900f, 80f), 64f, UIKit.Sun, TextAlignmentOptions.Center);
        title.text = "SELECT TRACK"; title.characterSpacing = 10f;

        for (int i = 0; i < cat.tracks.Count && i < 3; i++)
        {
            int idx = i;
            var t = cat.tracks[i];
            var cardImg = UIKit.Panel(scr, "Track_" + t.id, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 540f, -30f), new Vector2(500f, 620f), UIKit.PanelSolid);
            var card = cardImg.transform;
            var outline = UIKit.Panel(card, "Selected", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500f, 620f), UIKit.Sun, UIKit.ButtonOutline, false);
            var head = UIKit.Panel(card, "Header", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(472f, 230f), t.color, UIKit.Rounded, false).transform;
            var num = UIKit.Label(head, "Num", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 26f), new Vector2(400f, 140f), 130f, new Color(1f, 1f, 1f, 0.9f), TextAlignmentOptions.Center);
            num.text = (i + 1).ToString();
            var nm = UIKit.Label(head, "Name", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(460f, 46f), 36f, Color.white, TextAlignmentOptions.Center);
            nm.text = t.displayName.ToUpper();
            var desc = UIKit.Label(card, "Desc", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -262f), new Vector2(440f, 96f), 22f, UIKit.Muted, TextAlignmentOptions.Top, FontStyles.Normal);
            desc.textWrappingMode = TextWrappingModes.Normal;
            desc.text = t.description;
            var status = UIKit.Label(card, "Status", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -372f), new Vector2(440f, 110f), 24f, UIKit.Cream, TextAlignmentOptions.Top, FontStyles.Normal);
            status.textWrappingMode = TextWrappingModes.Normal;
            status.lineSpacing = 10f;
            var btn = UIKit.Button(card, "Action", "", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(420f, 92f), UIKit.Leaf, Color.white, () => TrackAction(idx), 32f);
            trackCards.Add((status, btn, PriceButtonLabel(btn, 30f, Color.white), outline));
        }

        UIKit.SecondaryButton(scr, "Back", "BACK", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(60f, 60f), new Vector2(240f, 84f), () => ShowScreen(homeScreen), 30f);
        return scr;
    }
}

/// <summary>Želva v menu: pomalu se otáčí, dýchá, rozhlíží se a mrká.</summary>
public class MenuTurtle : MonoBehaviour
{
    TurtleRig rig;
    Quaternion headRest, neckRest;
    Vector3 bodyScale;
    Vector3[] eyeScale = new Vector3[2];
    float blinkTimer = 2f, blink;

    void Start()
    {
        rig = GetComponentInChildren<TurtleRig>();
        if (rig == null) return;
        if (rig.head) headRest = rig.head.localRotation;
        if (rig.neck) neckRest = rig.neck.localRotation;
        if (rig.body) bodyScale = rig.body.localScale;
        for (int i = 0; i < 2; i++) if (rig.eyes[i]) eyeScale[i] = rig.eyes[i].localScale;
    }

    void Update()
    {
        float t = Time.time;
        transform.Rotate(0f, 14f * Time.deltaTime, 0f, Space.World);
        if (rig == null) return;
        if (rig.body) rig.body.localScale = new Vector3(bodyScale.x, bodyScale.y * (1f + Mathf.Sin(t * 2f) * 0.015f), bodyScale.z);
        float look = (Mathf.PerlinNoise(t * 0.3f, 1.7f) - 0.5f) * 70f;
        if (rig.neck) rig.neck.localRotation = neckRest * Quaternion.Euler(Mathf.Sin(t * 1.3f) * 4f, look * 0.5f, 0f);
        if (rig.head) rig.head.localRotation = headRest * Quaternion.Euler(0f, look * 0.5f, Mathf.Sin(t * 0.7f) * 6f);
        blinkTimer -= Time.deltaTime;
        if (blinkTimer <= 0f) { blink = 1f; blinkTimer = Random.Range(2f, 4.5f); }
        blink = Mathf.MoveTowards(blink, 0f, Time.deltaTime * 7f);
        float lid = 1f - Mathf.Sin(blink * Mathf.PI) * 0.9f;
        for (int i = 0; i < 2; i++)
            if (rig.eyes[i]) rig.eyes[i].localScale = new Vector3(eyeScale[i].x, eyeScale[i].y * lid, eyeScale[i].z);
    }
}
