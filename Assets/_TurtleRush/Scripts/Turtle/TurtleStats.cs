using UnityEngine;

/// <summary>
/// Data jedné želvy (rychlost, zrychlení, ovládání...).
/// Vytvoření: pravý klik v Projectu > Create > Turtle Rush > Turtle Stats.
/// Každá želva = jeden asset, takže se postavy dají snadno balancovat bez zásahu do kódu.
/// </summary>
[CreateAssetMenu(fileName = "NewTurtleStats", menuName = "Turtle Rush/Turtle Stats")]
public class TurtleStats : ScriptableObject
{
    [Header("Identita")]
    public string turtleName = "Shelly";
    [TextArea] public string description;

    [Header("Rychlost")]
    [Tooltip("Maximální rychlost vpřed (m/s).")]
    public float maxSpeed = 20f;
    [Tooltip("Maximální rychlost vzad (m/s).")]
    public float reverseSpeed = 6f;
    [Tooltip("Jak rychle želva zrychluje (m/s za sekundu).")]
    public float acceleration = 12f;
    [Tooltip("Zpomalení, když hráč nedrží plyn.")]
    public float deceleration = 8f;
    [Tooltip("Síla brzdy (plyn opačným směrem, než se jede).")]
    public float brakeForce = 25f;

    [Header("Ovládání")]
    [Tooltip("Rychlost zatáčení ve stupních za sekundu.")]
    public float handling = 120f;
    [Tooltip("0 = při nárazu silně odskočí, 1 = náraz skoro nevadí.")]
    [Range(0f, 1f)] public float stability = 0.5f;
    [Tooltip("Rychlost výskoku (m/s).")]
    public float jumpForce = 6f;
}
