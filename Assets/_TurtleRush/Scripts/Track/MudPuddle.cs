using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bahenní louže: kdo do ní vjede (po zemi), ztratí část rychlosti a chvíli jede pomaleji (i chvíli po vyjetí).
/// Přeskočení louže nezpomalí – počítá se jen kontakt se zemí uvnitř louže.
/// Collider musí být Trigger.
/// </summary>
[RequireComponent(typeof(Collider))]
public class MudPuddle : MonoBehaviour
{
    [Tooltip("Max. rychlost v bahně (násobek).")]
    [Range(0.1f, 1f)] public float slowMultiplier = 0.45f;
    [Tooltip("Jak dlouho zpomalení trvá po vyjetí z bahna (s).")]
    public float lingerTime = 1.2f;
    [Tooltip("Okamžitá ztráta rychlosti při vjezdu (0–1).")]
    [Range(0f, 1f)] public float entrySpeedLoss = 0.3f;
    public Color fxColor = new Color(0.28f, 0.18f, 0.1f);
    public Material fxMaterial;

    [Header("Bublinky")]
    public Transform[] bubbles;
    public float bubbleSize = 0.13f;
    [Tooltip("Rozsah, kde se bublinky objevují (polovina šířky a délky louže).")]
    public Vector2 bubbleArea = new Vector2(1.1f, 1.6f);

    readonly HashSet<TurtleController> inMud = new HashSet<TurtleController>();
    float[] bubbleT;
    float[] bubbleDur;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void Awake()
    {
        if (bubbles == null) return;
        bubbleT = new float[bubbles.Length];
        bubbleDur = new float[bubbles.Length];
        for (int i = 0; i < bubbles.Length; i++) { bubbleT[i] = Random.value; bubbleDur[i] = Random.Range(1.2f, 2.5f); }
    }

    void OnTriggerStay(Collider other)
    {
        TurtleController turtle = other.GetComponentInParent<TurtleController>();
        if (turtle == null || !turtle.IsGrounded) return; // ve vzduchu (skok přes louži) nic
        if (inMud.Add(turtle))
        {
            turtle.ApplySlow(slowMultiplier, lingerTime, entrySpeedLoss);
            Fx.Burst(turtle.transform.position + Vector3.up * 0.2f, fxColor, 16, fxMaterial, 3.5f, 0.22f, 2.5f);
        }
        else turtle.ApplySlow(slowMultiplier, lingerTime);
    }

    void OnTriggerExit(Collider other)
    {
        TurtleController turtle = other.GetComponentInParent<TurtleController>();
        if (turtle != null) inMud.Remove(turtle);
    }

    void Update()
    {
        if (bubbles == null || bubbleT == null) return;
        for (int i = 0; i < bubbles.Length; i++)
        {
            if (bubbles[i] == null) continue;
            bubbleT[i] += Time.deltaTime / bubbleDur[i];
            if (bubbleT[i] >= 1f)
            {
                bubbleT[i] = 0f;
                bubbleDur[i] = Random.Range(1.2f, 2.5f);
                bubbles[i].localPosition = new Vector3(Random.Range(-bubbleArea.x, bubbleArea.x), 0.05f, Random.Range(-bubbleArea.y, bubbleArea.y));
            }
            float t = bubbleT[i];
            float sizeNow = t < 0.85f ? Mathf.SmoothStep(0f, 1f, t / 0.85f) : Mathf.Lerp(1.15f, 0f, (t - 0.85f) / 0.15f);
            bubbles[i].localScale = new Vector3(1f, 0.8f, 1f) * bubbleSize * sizeNow;
        }
    }
}
