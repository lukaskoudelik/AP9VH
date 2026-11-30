using UnityEngine;

/// <summary>
/// Ukládání postupu mezi spuštěními hry (body, nejlepší časy, odemčené tratě) přes PlayerPrefs.
/// Statická třída – nepatří na žádný GameObject, volá se odkudkoli: ProgressManager.TotalPoints.
/// Později sem přibudou vylepšení želv a odemčené postavy.
/// </summary>
public static class ProgressManager
{
    const string PointsKey = "TotalPoints";
    const string BestTimePrefix = "BestTime_";
    const string UnlockPrefix = "Unlocked_";

    public static int TotalPoints => PlayerPrefs.GetInt(PointsKey, 0);

    public static void AddPoints(int amount)
    {
        PlayerPrefs.SetInt(PointsKey, TotalPoints + amount);
        PlayerPrefs.Save();
    }

    public static bool TrySpendPoints(int amount)
    {
        if (TotalPoints < amount) return false;
        PlayerPrefs.SetInt(PointsKey, TotalPoints - amount);
        PlayerPrefs.Save();
        return true;
    }

    /// <summary>Nejlepší čas na trati, nebo -1, pokud ještě nebyl zajetý.</summary>
    public static float GetBestTime(string trackId) => PlayerPrefs.GetFloat(BestTimePrefix + trackId, -1f);

    /// <summary>Uloží čas, pokud je lepší než dosavadní. Vrací true při novém rekordu.</summary>
    public static bool TrySetBestTime(string trackId, float time)
    {
        float best = GetBestTime(trackId);
        if (best >= 0f && time >= best) return false;
        PlayerPrefs.SetFloat(BestTimePrefix + trackId, time);
        PlayerPrefs.Save();
        return true;
    }

    public static bool IsTrackUnlocked(string trackId, bool unlockedByDefault = false)
        => PlayerPrefs.GetInt(UnlockPrefix + trackId, unlockedByDefault ? 1 : 0) == 1;

    public static void UnlockTrack(string trackId)
    {
        PlayerPrefs.SetInt(UnlockPrefix + trackId, 1);
        PlayerPrefs.Save();
    }

    public static void ResetAll()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }
}
