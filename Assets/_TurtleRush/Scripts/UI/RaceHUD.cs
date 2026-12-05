using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// HUD během závodu (pořadí, kolo, čas, aktivní efekty, odpočet, hlášky) a cílové menu.
/// Prvky vytváří RaceUIFactory. Volitelná pole můžou zůstat prázdná (podpora starého ručního HUD).
/// </summary>
public class RaceHUD : MonoBehaviour
{
    [System.Serializable]
    public class Row
    {
        public GameObject root;
        public Image background;
        public TMP_Text position, name, time;
    }

    [Header("Během závodu")]
    public TMP_Text positionText;
    public TMP_Text lapText;
    public RectTransform lapDotContainer;
    public TMP_Text timerText;
    public TMP_Text countdownText;
    public CanvasGroup messageGroup;
    public TMP_Text messageText;

    [Header("Efekty (místo rychloměru)")]
    public CanvasGroup boostChip;
    public RectTransform boostFill;
    public CanvasGroup slowChip;
    public RectTransform slowFill;

    [Header("Cílové menu")]
    public GameObject resultsPanel;
    public TMP_Text resultsTitle, resultsSubtitle;
    public Image medal;
    public TMP_Text medalText;
    public TMP_Text statTime, statPoints, statExtra;
    public List<Row> rows = new List<Row>();
    public string menuSceneName = "MainMenu";

    [Header("Starý HUD (volitelné)")]
    public TMP_Text speedText;
    public TMP_Text resultsText;

    readonly List<Image> lapDots = new List<Image>();
    RaceResult lastResult;
    bool showingResults;
    float refreshTimer, messageTimer;
    int lastLapShown = 1, lastPosition = -1, lastCountdown = -1, lastLapText = -1;
    string lastTimer = "";

    void Start()
    {
        if (resultsPanel != null) resultsPanel.SetActive(false);
        RaceManager rm = RaceManager.Instance;
        if (rm != null) rm.OnPlayerFinished += ShowResults;
        if (messageGroup != null) messageGroup.alpha = 0f;
        if (boostChip != null) boostChip.alpha = 0f;
        if (slowChip != null) slowChip.alpha = 0f;

        if (lapDotContainer != null && rm != null)
        {
            lapDotContainer.sizeDelta = new Vector2(rm.totalLaps * 26f - 8f, 18f);
            for (int i = 0; i < rm.totalLaps; i++)
            {
                var dot = UIKit.Panel(lapDotContainer, "Dot" + i, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                                      new Vector2(i * 26f, 0f), new Vector2(18f, 18f), new Color(1f, 1f, 1f, 0.2f), UIKit.Circle, false);
                lapDots.Add(dot);
            }
        }
    }

    void OnDestroy()
    {
        if (RaceManager.Instance != null) RaceManager.Instance.OnPlayerFinished -= ShowResults;
    }

    void Update()
    {
        RaceManager rm = RaceManager.Instance;
        if (rm == null) return;
        float dt = Time.deltaTime;

        // --- odpočet ---
        if (countdownText != null)
        {
            int c = rm.State == RaceState.Countdown ? Mathf.CeilToInt(rm.CountdownRemaining) : (rm.RaceTime < 1f ? 0 : -1);
            if (c != lastCountdown)
            {
                lastCountdown = c;
                countdownText.text = c > 0 ? c.ToString() : (c == 0 ? "GO!" : "");
                countdownText.color = c >= 3 ? UIKit.Berry : c == 2 ? new Color(1f, 0.6f, 0.2f) : c == 1 ? UIKit.Sun : UIKit.Leaf;
                Punch(countdownText, 0.5f);
            }
            if (c == 0)
            {
                Color col = countdownText.color;
                col.a = Mathf.Clamp01(1f - rm.RaceTime);
                countdownText.color = col;
            }
        }

        RacerProgress p = rm.Player;
        if (p == null) return;

        // --- pořadí ---
        int pos = rm.GetPosition(p);
        if (positionText != null && pos != lastPosition)
        {
            lastPosition = pos;
            string color = pos == 1 ? "#FFD233" : "#FFF7E6";
            positionText.text = $"<color={color}>{pos}.</color><size=45%><color=#C8D6C8> / {rm.Racers.Count}</color></size>";
            Punch(positionText, 0.35f);
        }

        // --- kolo ---
        int lap = Mathf.Min(p.currentLap, rm.totalLaps);
        if (lapText != null && lap != lastLapText) { lastLapText = lap; lapText.text = $"LAP {lap}/{rm.totalLaps}"; }
        for (int i = 0; i < lapDots.Count; i++)
            lapDots[i].color = i < lap - 1 ? UIKit.Leaf : (i == lap - 1 ? UIKit.Sun : new Color(1f, 1f, 1f, 0.2f));
        if (lap != lastLapShown && !p.finished)
        {
            lastLapShown = lap;
            ShowMessage(lap == rm.totalLaps ? "FINAL LAP!" : $"LAP {lap}");
        }

        // --- čas ---
        if (timerText != null)
        {
            string tt = FormatTime(p.finished ? p.finishTime : rm.RaceTime);
            if (tt != lastTimer) { lastTimer = tt; timerText.text = "<mspace=0.58em>" + tt + "</mspace>"; }
        }

        // --- efekty ---
        UpdateChip(boostChip, boostFill, p.Controller.BoostRemaining01, dt);
        UpdateChip(slowChip, slowFill, p.Controller.SlowRemaining01, dt);
        if (speedText != null) speedText.text = "";

        // --- hláška ---
        if (messageGroup != null)
        {
            messageTimer -= dt;
            float target = messageTimer > 0f ? 1f : 0f;
            messageGroup.alpha = Mathf.MoveTowards(messageGroup.alpha, target, dt * 4f);
        }

        if (showingResults)
        {
            refreshTimer -= dt;
            if (refreshTimer <= 0f) { refreshTimer = 0.5f; FillResults(); }
        }
    }

    static void UpdateChip(CanvasGroup chip, RectTransform fill, float value, float dt)
    {
        if (chip == null) return;
        chip.alpha = Mathf.MoveTowards(chip.alpha, value > 0.001f ? 1f : 0f, dt * 5f);
        if (fill != null && value > 0.001f) fill.anchorMax = new Vector2(value, 1f);
    }

    static void Punch(TMP_Text t, float strength)
    {
        var punch = t.GetComponent<UIPunch>();
        if (punch != null) punch.Punch(strength);
    }

    public void ShowMessage(string text, float time = 1.8f)
    {
        if (messageText == null) return;
        messageText.text = text;
        messageTimer = time;
        var punch = messageGroup != null ? messageGroup.GetComponent<UIPunch>() : null;
        if (punch != null) punch.Punch(0.4f);
    }

    void ShowResults(RaceResult result)
    {
        lastResult = result;
        showingResults = true;
        FillResults();
        if (resultsPanel != null) resultsPanel.SetActive(true);
        if (messageGroup != null) messageGroup.alpha = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void FillResults()
    {
        RaceManager rm = RaceManager.Instance;
        if (rm == null) return;
        RaceResult r = lastResult;
        var standings = rm.GetStandings();

        if (resultsTitle != null)
            resultsTitle.text = r.position == 1 ? "VICTORY!" : r.position <= 3 ? "PODIUM!" : "FINISHED";
        if (resultsSubtitle != null) resultsSubtitle.text = $"{Ordinal(r.position)} place of {r.totalRacers}";
        if (medal != null)
            medal.color = r.position == 1 ? UIKit.Gold : r.position == 2 ? UIKit.Silver : r.position == 3 ? UIKit.Bronze : new Color(0.4f, 0.5f, 0.42f);
        if (medalText != null) medalText.text = r.position.ToString();
        if (statTime != null) statTime.text = FormatTime(r.time);
        if (statPoints != null) statPoints.text = $"+{UIKit.Money(r.pointsEarned)}";
        if (statExtra != null)
        {
            float best = ProgressManager.GetBestTime(rm.trackId);
            statExtra.text = r.newBestTime ? "<color=#FFD233>NEW!</color>" : (best >= 0f ? FormatTime(best) : "—");
        }

        for (int i = 0; i < rows.Count; i++)
        {
            Row row = rows[i];
            bool has = i < standings.Count;
            if (row.root != null) row.root.SetActive(has);
            if (!has) continue;
            RacerProgress s = standings[i];
            row.position.text = (i + 1).ToString();
            row.name.text = s.racerName;
            row.time.text = s.finished ? FormatTime(s.finishTime) : "<color=#9AA89A>racing…</color>";
            Color baseCol = s.isPlayer ? new Color(UIKit.Leaf.r, UIKit.Leaf.g, UIKit.Leaf.b, 0.45f) : new Color(1f, 1f, 1f, i % 2 == 0 ? 0.08f : 0.04f);
            if (row.background != null) row.background.color = baseCol;
            row.position.color = i == 0 ? UIKit.Gold : i == 1 ? UIKit.Silver : i == 2 ? UIKit.Bronze : UIKit.Muted;
        }

        if (resultsText != null && rows.Count == 0)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"{Ordinal(r.position)} of {r.totalRacers}   Time: {FormatTime(r.time)}   Crowns: +{r.pointsEarned}");
            for (int i = 0; i < standings.Count; i++)
                sb.AppendLine($"{i + 1}. {standings[i].racerName}  {(standings[i].finished ? FormatTime(standings[i].finishTime) : "racing…")}");
            resultsText.text = sb.ToString();
        }
    }

    public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    public void BackToMenu() => SceneManager.LoadScene(menuSceneName);

    public static string Ordinal(int n)
    {
        int m100 = n % 100, m10 = n % 10;
        string suf = (m100 >= 11 && m100 <= 13) ? "th" : m10 == 1 ? "st" : m10 == 2 ? "nd" : m10 == 3 ? "rd" : "th";
        return n + suf;
    }

    public static string FormatTime(float seconds)
    {
        int minutes = (int)(seconds / 60f);
        float rest = seconds % 60f;
        return $"{minutes:00}:{rest:00.00}";
    }
}
