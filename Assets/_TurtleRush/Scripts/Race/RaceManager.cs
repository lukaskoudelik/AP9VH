using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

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

    /// <summary>Aktuální pořadí všech závodníků (1. místo první).</summary>
    public List<RacerProgress> GetStandings()
    {
        return Racers
            .OrderByDescending(r => r.finished)
            .ThenBy(r => r.finished ? r.finishTime : 0f)
            .ThenByDescending(r => r.currentLap)
            .ThenByDescending(CheckpointsPassedThisLap)
            .ThenBy(DistanceToNextCheckpoint)
            .ToList();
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
        if (racer.lastCheckpoint != null)
            racer.Controller.Respawn(racer.lastCheckpoint.RespawnPosition, racer.lastCheckpoint.RespawnRotation);
        else
            racer.Controller.Respawn(racer.SpawnPosition, racer.SpawnRotation);
    }
}
