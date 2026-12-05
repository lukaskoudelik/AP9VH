using UnityEngine;

/// <summary>
/// Odkazy na pohyblivé části modelu želvy. Vyplňuje ho generátor modelu (Turtle Rush > Turtle Model Builder).
/// Když budete mít jiný model rozdělený na části, stačí tyto odkazy přiřadit ručně a animace bude fungovat.
/// </summary>
public class TurtleRig : MonoBehaviour
{
    [Tooltip("Tělo s krunýřem – houpání, náklon, zmáčknutí.")]
    public Transform body;
    public Transform neck;
    public Transform head;
    [Tooltip("Nohy v pořadí: přední levá, přední pravá, zadní levá, zadní pravá. Pivot v kyčli.")]
    public Transform[] legs = new Transform[4];
    public Transform tail;
    public Transform[] eyes = new Transform[2];
}
