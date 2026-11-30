using UnityEngine;

/// <summary>
/// Stav jednoho závodníka v závodě (kolo, další checkpoint, cíl...).
/// Patří na každou želvu – hráče i AI. Hráč musí mít zaškrtnuté isPlayer.
/// </summary>
[RequireComponent(typeof(TurtleController))]
public class RacerProgress : MonoBehaviour
{
    public string racerName = "Turtle";
    public bool isPlayer;

    [Header("Jen pro čtení (ladění)")]
    public int currentLap;
    public int nextCheckpoint;
    public bool finished;
    public float finishTime;
    public int collectedPoints;

    [HideInInspector] public Checkpoint lastCheckpoint;

    public TurtleController Controller { get; private set; }
    public Vector3 SpawnPosition { get; private set; }
    public Quaternion SpawnRotation { get; private set; }

    void Awake()
    {
        Controller = GetComponent<TurtleController>();
        SpawnPosition = transform.position;
        SpawnRotation = transform.rotation;
    }
}
