using UnityEngine;

/// <summary>
/// Trasa pro AI. Prázdný GameObject, jehož potomci (prázdné objekty) jsou body trasy v pořadí jízdy.
/// Trasa je uzavřená (poslední bod navazuje na první). Ve Scene view se vykreslí jako čára.
/// </summary>
public class WaypointPath : MonoBehaviour
{
    public Color gizmoColor = Color.green;

    public int Count => transform.childCount;
    public Vector3 GetPoint(int index) => transform.GetChild(index).position;

    /// <summary>Nejbližší bod, který je před daným objektem (ne za ním).</summary>
    public int GetIndexAhead(Transform from)
    {
        if (Count == 0) return 0;
        int closest = 0;
        float best = float.MaxValue;
        for (int i = 0; i < Count; i++)
        {
            float d = (GetPoint(i) - from.position).sqrMagnitude;
            if (d < best) { best = d; closest = i; }
        }
        bool isBehind = Vector3.Dot(from.forward, GetPoint(closest) - from.position) < 0f;
        return isBehind ? (closest + 1) % Count : closest;
    }

    void OnDrawGizmos()
    {
        if (Count < 2) return;
        Gizmos.color = gizmoColor;
        for (int i = 0; i < Count; i++)
        {
            Vector3 a = GetPoint(i);
            Vector3 b = GetPoint((i + 1) % Count);
            Gizmos.DrawSphere(a, 0.4f);
            Gizmos.DrawLine(a, b);
        }
    }
}
