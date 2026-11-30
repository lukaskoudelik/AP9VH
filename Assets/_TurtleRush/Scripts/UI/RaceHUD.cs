using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// HUD během závodu (odpočet, kolo, pozice, čas, rychlost) a panel s výsledky.
/// Dejte na Canvas a přetáhněte textová pole (TextMeshPro). Volitelná pole můžou zůstat prázdná.
/// Tlačítka v panelu výsledků napojte na Restart() a BackToMenu().
/// </summary>
public class RaceHUD : MonoBehaviour
{
    [Header("Během závodu")]
    public TMP_Text countdownText;
    public TMP_Text lapText;
    public TMP_Text positionText;
    public TMP_Text timerText;
    public TMP_Text speedText;

    [Header("Výsledky")]
    public GameObject resultsPanel;
    public TMP_Text resultsText;
    public string menuSceneName = "MainMenu";

    void Start()
    {
        if (resultsPanel != null) resultsPanel.SetActive(false);
        if (RaceManager.Instance != null) RaceManager.Instance.OnPlayerFinished += ShowResults;
    }

    void OnDestroy()
    {
        if (RaceManager.Instance != null) RaceManager.Instance.OnPlayerFinished -= ShowResults;
    }

    void Update()
    {
        RaceManager rm = RaceManager.Instance;
        if (rm == null) return;

        if (countdownText != null)
        {
            if (rm.State == RaceState.Countdown) countdownText.text = Mathf.CeilToInt(rm.CountdownRemaining).ToString();
            else if (rm.RaceTime < 1f) countdownText.text = "GO!";
            else countdownText.text = "";
        }

        RacerProgress p = rm.Player;
        if (p == null) return;

        if (lapText != null) lapText.text = $"Kolo {Mathf.Min(p.currentLap, rm.totalLaps)}/{rm.totalLaps}";
        if (positionText != null) positionText.text = $"{rm.GetPosition(p)}/{rm.Racers.Count}";
        if (timerText != null) timerText.text = FormatTime(p.finished ? p.finishTime : rm.RaceTime);
        if (speedText != null) speedText.text = $"{p.Controller.ActualSpeed * 3.6f:0} km/h";
    }

    void ShowResults(RaceResult result)
    {
        if (resultsPanel == null || resultsText == null) return;

        var sb = new StringBuilder();
        sb.AppendLine($"<size=150%>{result.position}. místo z {result.totalRacers}</size>");
        sb.AppendLine($"Čas: {FormatTime(result.time)}{(result.newBestTime ? "  <color=#FFD700>NOVÝ REKORD!</color>" : "")}");
        sb.AppendLine($"Získané body: +{result.pointsEarned}  (celkem {ProgressManager.TotalPoints})");
        if (result.unlockedTrack) sb.AppendLine("<color=#7CFC00>Odemčena nová trať!</color>");
        sb.AppendLine();

        var standings = RaceManager.Instance.GetStandings();
        for (int i = 0; i < standings.Count; i++)
        {
            RacerProgress r = standings[i];
            string time = r.finished ? FormatTime(r.finishTime) : "jede…";
            sb.AppendLine($"{i + 1}. {r.racerName}  {time}");
        }

        resultsText.text = sb.ToString();
        resultsPanel.SetActive(true);
    }

    public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    public void BackToMenu() => SceneManager.LoadScene(menuSceneName);

    public static string FormatTime(float seconds)
    {
        int minutes = (int)(seconds / 60f);
        float rest = seconds % 60f;
        return $"{minutes:00}:{rest:00.00}";
    }
}
