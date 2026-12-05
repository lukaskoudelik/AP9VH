using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Vytvoří závodní HUD a cílové menu ve stylu hry (UIKit).</summary>
public static class RaceUIFactory
{
    public static RaceHUD Create()
    {
        Canvas canvas = UIKit.Canvas("RaceUI", 10);
        Transform root = canvas.transform;
        var hud = canvas.gameObject.AddComponent<RaceHUD>();
        var TL = new Vector2(0f, 1f); var TR = new Vector2(1f, 1f); var BL = new Vector2(0f, 0f); var C = new Vector2(0.5f, 0.5f);

        // --- vlevo nahoře: pořadí + kolo ---
        var posCard = UIKit.Panel(root, "PositionCard", TL, TL, new Vector2(36f, -36f), new Vector2(300f, 176f), UIKit.PanelBg).transform;
        hud.positionText = UIKit.Label(posCard, "Position", TL, new Vector2(0f, 0.5f), new Vector2(26f, -64f), new Vector2(240f, 110f), 96f, UIKit.Cream, TextAlignmentOptions.Left);
        hud.positionText.gameObject.AddComponent<UIPunch>();
        hud.lapText = UIKit.Label(posCard, "Lap", BL, BL, new Vector2(28f, 20f), new Vector2(150f, 40f), 28f, UIKit.Sun, TextAlignmentOptions.Left);
        hud.lapText.characterSpacing = 6f;
        hud.lapDotContainer = UIKit.Rect(posCard, "LapDots", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 31f), new Vector2(90f, 18f));

        // --- vpravo nahoře: čas ---
        var timeCard = UIKit.Panel(root, "TimeCard", TR, TR, new Vector2(-36f, -36f), new Vector2(320f, 118f), UIKit.PanelBg).transform;
        var tl = UIKit.Label(timeCard, "TimeLabel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(300f, 30f), 22f, UIKit.Sun, TextAlignmentOptions.Center);
        tl.text = "TIME"; tl.characterSpacing = 12f;
        hud.timerText = UIKit.Label(timeCard, "Timer", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(300f, 70f), 56f, UIKit.Cream, TextAlignmentOptions.Center);

        // --- vlevo dole: aktivní efekty ---
        var fx = UIKit.Rect(root, "Effects", BL, BL, new Vector2(36f, 36f), new Vector2(380f, 170f));
        hud.boostChip = Chip(fx, "BoostChip", new Vector2(0f, 0f), "BOOST", "+", UIKit.Berry, out hud.boostFill);
        hud.slowChip = Chip(fx, "SlowChip", new Vector2(0f, 88f), "MUD", "−", UIKit.Mud, out hud.slowFill);

        // --- střed: odpočet a hlášky ---
        hud.countdownText = UIKit.Label(root, "Countdown", C, C, new Vector2(0f, 40f), new Vector2(1000f, 300f), 240f, UIKit.Cream, TextAlignmentOptions.Center);
        hud.countdownText.outlineWidth = 0.12f;
        hud.countdownText.outlineColor = new Color32(20, 30, 20, 200);
        hud.countdownText.gameObject.AddComponent<UIPunch>();

        var msg = UIKit.Panel(root, "Message", new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -250f), new Vector2(640f, 104f), UIKit.PanelBg, UIKit.Pill);
        hud.messageGroup = msg.gameObject.AddComponent<CanvasGroup>();
        msg.gameObject.AddComponent<UIPunch>();
        hud.messageText = UIKit.Label(msg.transform, "Text", C, C, Vector2.zero, new Vector2(620f, 100f), 54f, UIKit.Sun, TextAlignmentOptions.Center);
        hud.messageText.characterSpacing = 6f;

        // vpravo dole: minimapa
        var mapCard = UIKit.Panel(root, "MiniMap", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 36f), new Vector2(330f, 330f), UIKit.PanelBg);
        mapCard.gameObject.AddComponent<MiniMap>();

        BuildResults(hud, root);
        return hud;
    }

    static CanvasGroup Chip(Transform parent, string name, Vector2 pos, string title, string icon, Color color, out RectTransform fill)
    {
        var chip = UIKit.Panel(parent, name, Vector2.zero, Vector2.zero, pos, new Vector2(360f, 76f), UIKit.PanelBg, UIKit.Pill);
        var g = chip.gameObject.AddComponent<CanvasGroup>();
        var ic = UIKit.Panel(chip.transform, "Icon", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(56f, 56f), color, UIKit.Circle, false);
        var it = UIKit.Label(ic.transform, "Sym", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(56f, 56f), 44f, Color.white, TextAlignmentOptions.Center);
        it.text = icon;
        var t = UIKit.Label(chip.transform, "Title", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(82f, -8f), new Vector2(260f, 30f), 24f, UIKit.Cream, TextAlignmentOptions.Left);
        t.text = title; t.characterSpacing = 6f;
        var barBg = UIKit.Panel(chip.transform, "Bar", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(84f, 16f), new Vector2(250f, 14f), new Color(1f, 1f, 1f, 0.15f), UIKit.Pill, false);
        var f = UIKit.Panel(barBg.transform, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, color, UIKit.Pill, false);
        fill = f.rectTransform;
        fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.offsetMin = fill.offsetMax = Vector2.zero;
        return g;
    }

    static void BuildResults(RaceHUD hud, Transform root)
    {
        var dim = UIKit.Rect(root, "ResultsPanel", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        UIKit.Stretch(dim);
        var dimImg = dim.gameObject.AddComponent<Image>();
        dimImg.color = new Color(0.02f, 0.05f, 0.03f, 0.55f);
        hud.resultsPanel = dim.gameObject;

        var T = new Vector2(0.5f, 1f);
        var card = UIKit.Panel(dim, "Card", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 900f), UIKit.PanelSolid).transform;
        card.gameObject.AddComponent<CanvasGroup>();
        card.gameObject.AddComponent<UIAppear>().slideFrom = new Vector2(0f, -60f);

        // medaile
        var ring = UIKit.Panel(card, "MedalRing", T, T, new Vector2(0f, -34f), new Vector2(132f, 132f), new Color(1f, 1f, 1f, 0.12f), UIKit.Circle, false);
        hud.medal = UIKit.Panel(ring.transform, "Medal", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(112f, 112f), UIKit.Gold, UIKit.Circle, true);
        hud.medalText = UIKit.Label(hud.medal.transform, "Num", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(112f, 112f), 64f, new Color(0.15f, 0.12f, 0.05f), TextAlignmentOptions.Center, FontStyles.Bold, false);

        hud.resultsTitle = UIKit.Label(card, "Title", T, T, new Vector2(0f, -176f), new Vector2(820f, 74f), 64f, UIKit.Sun, TextAlignmentOptions.Center);
        hud.resultsTitle.characterSpacing = 4f;
        hud.resultsSubtitle = UIKit.Label(card, "Subtitle", T, T, new Vector2(0f, -248f), new Vector2(820f, 40f), 30f, UIKit.Muted, TextAlignmentOptions.Center, FontStyles.Normal);

        // statistiky
        string[] labels = { "TIME", "CROWNS", "BEST" };
        TMP_Text[] values = new TMP_Text[3];
        for (int i = 0; i < 3; i++)
        {
            var box = UIKit.Panel(card, "Stat" + i, T, T, new Vector2((i - 1) * 262f, -306f), new Vector2(246f, 104f), UIKit.PanelLight, UIKit.Rounded, false).transform;
            var l = UIKit.Label(box, "Label", T, T, new Vector2(0f, -12f), new Vector2(230f, 26f), 20f, UIKit.Sun, TextAlignmentOptions.Center);
            l.text = labels[i]; l.characterSpacing = 10f;
            values[i] = UIKit.Label(box, "Value", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(230f, 56f), 42f, UIKit.Cream, TextAlignmentOptions.Center);
        }
        hud.statTime = values[0]; hud.statPoints = values[1]; hud.statExtra = values[2];
        // mince vedle odměny
        var coin = UIKit.Rect(values[1].transform.parent, "Coin", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(26f, 22f), new Vector2(36f, 36f));
        var ci = coin.gameObject.AddComponent<Image>(); ci.sprite = UIKit.Coin; ci.preserveAspect = true; ci.raycastTarget = false;

        // tabulka
        for (int i = 0; i < 6; i++)
        {
            var bg = UIKit.Panel(card, "Row" + i, T, T, new Vector2(0f, -432f - i * 56f), new Vector2(780f, 52f), new Color(1f, 1f, 1f, 0.06f), UIKit.Rounded, false);
            var row = new RaceHUD.Row { root = bg.gameObject, background = bg };
            row.position = UIKit.Label(bg.transform, "Pos", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(60f, 48f), 32f, UIKit.Muted, TextAlignmentOptions.Center);
            row.name = UIKit.Label(bg.transform, "Name", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(96f, 0f), new Vector2(420f, 48f), 30f, UIKit.Cream, TextAlignmentOptions.Left, FontStyles.Bold);
            row.time = UIKit.Label(bg.transform, "Time", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(220f, 48f), 30f, UIKit.Cream, TextAlignmentOptions.Right, FontStyles.Normal);
            hud.rows.Add(row);
        }

        UIKit.Button(card, "RestartButton", "RETRY", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-170f, 36f), new Vector2(300f, 84f), UIKit.Leaf, Color.white, hud.Restart, 36f);
        UIKit.SecondaryButton(card, "MenuButton", "MENU", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(170f, 36f), new Vector2(300f, 84f), hud.BackToMenu, 34f);

        dim.gameObject.SetActive(false);
    }
}
