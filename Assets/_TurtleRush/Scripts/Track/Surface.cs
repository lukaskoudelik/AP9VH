using UnityEngine;

/// <summary>
/// Dejte na objekt s colliderem (bláto, písek, tráva vedle trati...). Mění maximální rychlost želvy.
/// 1 = normální, 0.5 = poloviční rychlost, 1.2 = rychlejší povrch.
/// </summary>
public class Surface : MonoBehaviour
{
    [Min(0.1f)] public float speedMultiplier = 0.6f;
}
