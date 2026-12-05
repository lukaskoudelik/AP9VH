using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Splines;

public enum RaceState { Countdown, Racing, Finished }

public struct RaceResult
{
    public int position;
    public int totalRacers;
    public float time;
    public int pointsEarned;
    public bool newBestTime;
    public bool unlockedTrack;
}

/// <summary>
/// Řídí závod: odpočet, kola, checkpointy, pořadí, cíl, odměny a respawn.
/// Jeden v každé scéně s tratí. Checkpoint 0 v seznamu = startovní/cílová čára.
/// Závodníci stojí na startu TĚSNĚ ZA cílovou čárou (už ji minuli) a začínají v 1. kole.
/// </summary>
public class RaceManager : MonoBehaviour
{
    public static RaceManager Instance { get; private set; }

    [Header("Trať")]
    [Tooltip("Unikátní ID trati – pod ním se ukládá nejlepší čas.")]
    public string trackId = "Track01";
    [Min(1)] public int totalLaps = 2;
    [Tooltip("Checkpointy v pořadí jízdy. Prvek 0 = cílová čára.")]
    public List<Checkpoint> checkpoints = new List<Checkpoint>();
    public float countdownTime = 3f;

    [Header("Odměny")]
    [Tooltip("Body za 1., 2., 3., ... místo.")]
    public int[] pointsForPosition = { 100, 60, 30, 10 };
    [Tooltip("Trať, která se odemkne po dobrém umístění (prázdné = nic).")]
    public string unlockTrackId = "Track02";
    [Tooltip("Nejhorší umístění, které ještě odemkne další trať.")]
    public int unlockMaxPosition = 3;

    public RaceState State { get; private set; } = RaceState.Countdown;
    public float RaceTime { get; private set; }
    public float CountdownRemaining { get; private set; }
    public List<RacerProgress> Racers { get; private set; } = new List<RacerProgress>();
    public RacerProgress Player { get; private set; }

    /// <summary>Vyvolá se, když hráč projede cílem. HUD na to zobrazí výsledky.</summary>
    public event Action<RaceResult> OnPlayerFinished;

    readonly List<RacerProgress> finishOrder = new List<RacerProgress>();

    void Awake()
    {
        Instance = this;
        for (int i = 0; i < checkpoints.Count; i++)
            if (checkpoints[i] != null) checkpoints[i].index = i;

        if (checkpoints.Count == 0) Debug.LogError("RaceManager: nejsou nastavené žádné checkpointy!", this);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        Racers = FindObjectsByType<RacerProgress>(FindObjectsSortMode.None).ToList();
        foreach (RacerProgress r in Racers)
        {
            r.currentLap = 1;
            r.nextCheckpoint = checkpoints.Count > 1 ? 1 : 0;
            r.finished = false;
            r.lastCheckpoint = null;
            if (r.isPlayer) Player = r;
            r.Controller.controlsEnabled = false;
        }
        if (Player == null) Debug.LogWarning("RaceManager: žádný závodník nemá zaškrtnuté isPlayer.", this);

        InitTrack();
        StartCoroutine(CountdownRoutine());
    }

    IEnumerator CountdownRoutine()
    {
        State = RaceState.Countdown;
        CountdownRemaining = countdownTime;
        while (CountdownRemaining > 0f)
        {
            CountdownRemaining -= Time.deltaTime;
            yield return null;
        }
        CountdownRemaining = 0f;
        State = RaceState.Racing;
        foreach (RacerProgress r in Racers) r.Controller.controlsEnabled = true;
    }

    void Update()
    {
        if (State != RaceState.Countdown) RaceTime += Time.deltaTime;
        TrackProgress();
    }

    // ------------------------------------------------------------------ sledování postupu po trati
    // Checkpoint se započítá i bez průjezdu branou (zkratka trávou, vysoký skok): podle polohy
    // závodníka na křivce trati se pozná, že bod checkpointu minul.
    Vector3[] trackPts;
    float trackStep, trackLength;
    float[] checkpointDist;
    readonly Dictionary<RacerProgress, (int idx, float dist)> trackState = new Dictionary<RacerProgress, (int, float)>();

    void InitTrack()
    {
        var info = FindFirstObjectByType<TrackInfo>();
        var spline = info != null ? info.GetComponent<SplineContainer>() : null;
        if (spline == null || checkpoints.Count == 0) return;
        trackLength = spline.CalculateLength();
        int n = Mathf.Max(64, Mathf.CeilToInt(trackLength));
        trackStep = trackLength / n;
        trackPts = new Vector3[n];
        for (int i = 0; i < n; i++) trackPts[i] = (Vector3)spline.EvaluatePosition((float)i / n);
        checkpointDist = new float[checkpoints.Count];
        for (int k = 0; k < checkpoints.Count; k++)
            checkpointDist[k] = checkpoints[k] != null ? Nearest(checkpoints[k].transform.position, -1) * trackStep : 0f;
    }

    int Nearest(Vector3 p, int around)
    {
        int n = trackPts.Length, best = 0; float bd = float.MaxValue;
        int from = around < 0 ? 0 : around - 30, to = around < 0 ? n - 1 : around + 30;
        for (int i = from; i <= to; i++)
        {
            int j = ((i % n) + n) % n;
            float dx = trackPts[j].x - p.x, dz = trackPts[j].z - p.z;
            float d = dx * dx + dz * dz;
            if (d < bd) { bd = d; best = j; }
        }
        return best;
    }

    float Wrap(float d) => Mathf.Repeat(d + trackLength / 2f, trackLength) - trackLength / 2f;

    void TrackProgress()
    {
        if (trackPts == null || State == RaceState.Countdown) return;
        foreach (RacerProgress r in Racers)
        {
            if (r == null || r.finished) continue;
            int around = trackState.TryGetValue(r, out var st) ? st.idx : -1;
            int idx = Nearest(r.transform.position, around);
            float d = idx * trackStep;
            if (around >= 0)
            {
                float delta = Wrap(d - st.dist);
                // normální jízda vpřed (ne teleport): zkontrolovat, jestli nepřejel další checkpoint
                for (int guard = 0; guard < checkpoints.Count && delta > 0f && delta < 60f && !r.finished; guard++)
                {
                    int next = r.nextCheckpoint;
                    float toCp = Wrap(checkpointDist[next] - st.dist);
                    if (toCp <= 0f || toCp > delta) break;
                    OnCheckpointPassed(r, checkpoints[next]);
                    if (r.nextCheckpoint == next) break; // nezapočítalo se (např. odpočet)
                }
            }
            trackState[r] = (idx, d);
        }
    }

    /// <summary>Volá Checkpoint, když jím projede závodník.</summary>
    public void OnCheckpointPassed(RacerProgress racer, Checkpoint checkpoint)
    {
        if (State == RaceState.Countdown || racer.finished || checkpoints.Count == 0) return;
        if (checkpoint.index != racer.nextCheckpoint) return; // špatné pořadí / zkratka mimo trať

        racer.lastCheckpoint = checkpoint;

        if (checkpoint.index == 0)
        {
            if (racer.currentLap >= totalLaps) { FinishRacer(racer); return; }
            racer.currentLap++;
        }
        racer.nextCheckpoint = (checkpoint.index + 1) % checkpoints.Count;
    }

    void FinishRacer(RacerProgress racer)
    {
        racer.finished = true;
        racer.finishTime = RaceTime;
        racer.Controller.controlsEnabled = false; // dojede setrvačností
        finishOrder.Add(racer);

        if (!racer.isPlayer) return;

        State = RaceState.Finished;
        int position = finishOrder.Count;
        int points = (position - 1 < pointsForPosition.Length ? pointsForPosition[position - 1] : 0)
                     + racer.collectedPoints;

        ProgressManager.AddPoints(points);
        if (position == 1) ProgressManager.AddWin(trackId);
        ProgressManager.TrySetBestPlace(trackId, position);
        bool newBest = ProgressManager.TrySetBestTime(trackId, racer.finishTime);

        bool unlocked = false;
        if (!string.IsNullOrEmpty(unlockTrackId) && position <= unlockMaxPosition
            && !ProgressManager.IsTrackUnlocked(unlockTrackId))
        {
            ProgressManager.UnlockTrack(unlockTrackId);
            unlocked = true;
        }

        OnPlayerFinished?.Invoke(new RaceResult
        {
            position = position,
            totalRacers = Racers.Count,
            time = racer.finishTime,
            pointsEarned = points,
            newBestTime = newBest,
            unlockedTrack = unlocked
        });
    }

    readonly List<RacerProgress> standings = new List<RacerProgress>();
    int standingsFrame = -1;
    Comparison<RacerProgress> standingsComparer;

    /// <summary>Aktuální pořadí všech závodníků (1. místo první). Počítá se jednou za snímek, bez alokací.</summary>
    public List<RacerProgress> GetStandings()
    {
        if (standingsFrame == Time.frameCount) return standings;
        standingsFrame = Time.frameCount;
        if (standingsComparer == null) standingsComparer = CompareRacers;
        standings.Clear();
        standings.AddRange(Racers);
        standings.Sort(standingsComparer);
        return standings;
    }

    int CompareRacers(RacerProgress a, RacerProgress b)
    {
        if (a.finished != b.finished) return a.finished ? -1 : 1;
        if (a.finished) return a.finishTime.CompareTo(b.finishTime);
        if (a.currentLap != b.currentLap) return b.currentLap.CompareTo(a.currentLap);
        int ca = CheckpointsPassedThisLap(a), cb = CheckpointsPassedThisLap(b);
        if (ca != cb) return cb.CompareTo(ca);
        return DistanceToNextCheckpoint(a).CompareTo(DistanceToNextCheckpoint(b));
    }

    public int GetPosition(RacerProgress racer) => GetStandings().IndexOf(racer) + 1;

    int CheckpointsPassedThisLap(RacerProgress r) => r.nextCheckpoint == 0 ? checkpoints.Count : r.nextCheckpoint;

    float DistanceToNextCheckpoint(RacerProgress r)
    {
        if (checkpoints.Count == 0) return 0f;
        return Vector3.Distance(r.transform.position, checkpoints[r.nextCheckpoint].transform.position);
    }

    /// <summary>Vrátí závodníka na poslední projetý checkpoint (nebo na start).</summary>
    public void RespawnRacer(RacerProgress racer)
    {
        trackState.Remove(racer); // po přesunu hledat pozici na trati znovu
        if (racer.lastCheckpoint != null)
            racer.Controller.Respawn(racer.lastCheckpoint.RespawnPosition, racer.lastCheckpoint.RespawnRotation);
        else
            racer.Controller.Respawn(racer.SpawnPosition, racer.SpawnRotation);
    }
}
