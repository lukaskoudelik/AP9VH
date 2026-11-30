using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Jednoduché hlavní menu. Tlačítka napojte na Play(), Quit(), ResetProgress().
/// Později sem přibude výběr želvy a výběr tratě.
/// </summary>
public class MainMenu : MonoBehaviour
{
    public string firstTrackScene = "Track01";
    public string firstTrackId = "Track01";
    public TMP_Text pointsText;
    public TMP_Text bestTimeText;

    void Start() => Refresh();

    void Refresh()
    {
        if (pointsText != null) pointsText.text = $"Body: {ProgressManager.TotalPoints}";
        if (bestTimeText != null)
        {
            float best = ProgressManager.GetBestTime(firstTrackId);
            bestTimeText.text = best < 0f ? "Nejlepší čas: —" : $"Nejlepší čas: {RaceHUD.FormatTime(best)}";
        }
    }

    public void Play() => SceneManager.LoadScene(firstTrackScene);

    public void ResetProgress()
    {
        ProgressManager.ResetAll();
        Refresh();
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
