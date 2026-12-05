using UnityEngine;

/// <summary>
/// Ukládání postupu mezi spuštěními hry přes PlayerPrefs: body, nejlepší časy, vítězství,
/// odemčené tratě, vlastněné postavy a skiny, vylepšení vlastností a aktuální výběr.
/// Statická třída – volá se odkudkoli: ProgressManager.TotalPoints.
/// </summary>
public static class ProgressManager
{
    const string PointsKey = "TotalPoints";
    const string BestTimePrefix = "BestTime_";
    const string UnlockPrefix = "Unlocked_";
    const string WinsPrefix = "Wins_";
    const string CharPrefix = "OwnChar_";
    const string SkinPrefix = "OwnSkin_";
    const string LevelPrefix = "Lvl_";
    const string SelCharKey = "SelChar";
    const string SelSkinKey = "SelSkin";
    const string SelTrackKey = "SelTrack";

    // ---------------------------------------------------------------- body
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

    // ---------------------------------------------------------------- tratě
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

    const string PlacePrefix = "BestPlace_";

    /// <summary>Nejlepší umístění na trati (1 = vítězství), 0 = ještě nezávodil.</summary>
    public static int GetBestPlace(string trackId) => PlayerPrefs.GetInt(PlacePrefix + trackId, 0);

    public static void TrySetBestPlace(string trackId, int place)
    {
        int best = GetBestPlace(trackId);
        if (best != 0 && place >= best) return;
        PlayerPrefs.SetInt(PlacePrefix + trackId, place);
        PlayerPrefs.Save();
    }

    public static int GetWins(string trackId) => PlayerPrefs.GetInt(WinsPrefix + trackId, 0);

    public static void AddWin(string trackId)
    {
        PlayerPrefs.SetInt(WinsPrefix + trackId, GetWins(trackId) + 1);
        PlayerPrefs.Save();
    }

    public static string SelectedTrack
    {
        get => PlayerPrefs.GetString(SelTrackKey, "Track01");
        set { PlayerPrefs.SetString(SelTrackKey, value); PlayerPrefs.Save(); }
    }

    // ---------------------------------------------------------------- postavy a skiny
    public static bool IsCharacterOwned(string id, bool ownedByDefault = false)
        => PlayerPrefs.GetInt(CharPrefix + id, ownedByDefault ? 1 : 0) == 1;

    public static bool BuyCharacter(string id, int price)
    {
        if (IsCharacterOwned(id) || !TrySpendPoints(price)) return false;
        PlayerPrefs.SetInt(CharPrefix + id, 1);
        PlayerPrefs.Save();
        return true;
    }

    public static bool IsSkinOwned(string id, bool ownedByDefault = false)
        => PlayerPrefs.GetInt(SkinPrefix + id, ownedByDefault ? 1 : 0) == 1;

    public static bool BuySkin(string id, int price)
    {
        if (IsSkinOwned(id) || !TrySpendPoints(price)) return false;
        PlayerPrefs.SetInt(SkinPrefix + id, 1);
        PlayerPrefs.Save();
        return true;
    }

    public static string SelectedCharacter
    {
        get => PlayerPrefs.GetString(SelCharKey, "classic");
        set { PlayerPrefs.SetString(SelCharKey, value); PlayerPrefs.Save(); }
    }

    public static string SelectedSkin
    {
        get => PlayerPrefs.GetString(SelSkinKey, "green");
        set { PlayerPrefs.SetString(SelSkinKey, value); PlayerPrefs.Save(); }
    }

    // ---------------------------------------------------------------- vylepšení (úroveň 1–5)
    public static int GetLevel(string characterId, string stat) => PlayerPrefs.GetInt($"{LevelPrefix}{characterId}_{stat}", 1);

    public static bool Upgrade(string characterId, string stat, int cost, int maxLevel = 5)
    {
        int lvl = GetLevel(characterId, stat);
        if (lvl >= maxLevel || !TrySpendPoints(cost)) return false;
        PlayerPrefs.SetInt($"{LevelPrefix}{characterId}_{stat}", lvl + 1);
        PlayerPrefs.Save();
        return true;
    }

    public static void ResetAll()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }
}
