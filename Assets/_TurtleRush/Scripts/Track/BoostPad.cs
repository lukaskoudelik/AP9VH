using UnityEngine;

/// <summary>Zrychlovací plocha na trati. Collider musí být Trigger.</summary>
[RequireComponent(typeof(Collider))]
public class BoostPad : MonoBehaviour
{
    public float speedMultiplier = 1.5f;
    public float duration = 1.5f;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        TurtleController turtle = other.GetComponentInParent<TurtleController>();
        if (turtle != null) turtle.ApplyBoost(speedMultiplier, duration);
    }
}
