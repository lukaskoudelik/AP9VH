using UnityEngine;

/// <summary>Odrazová plocha – vystřelí želvu do vzduchu (např. přes propast). Collider musí být Trigger.</summary>
[RequireComponent(typeof(Collider))]
public class JumpPad : MonoBehaviour
{
    public float launchVelocity = 12f;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        TurtleController turtle = other.GetComponentInParent<TurtleController>();
        if (turtle != null) turtle.Launch(launchVelocity);
    }
}
