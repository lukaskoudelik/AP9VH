using UnityEngine;

/// <summary>
/// Kamera ze třetí osoby za želvou. Dejte na Main Camera a přetáhněte hráče do Target.
/// (Alternativa: balíček Cinemachine – pro začátek stačí tohle.)
/// </summary>
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    [Tooltip("Pozice kamery vůči želvě (X stranou, Y nahoru, Z dozadu = záporné).")]
    public Vector3 offset = new Vector3(0f, 3f, -7f);
    [Tooltip("Výška bodu, na který kamera míří.")]
    public float lookHeight = 1f;
    public float followSmoothing = 8f;
    public float rotationSmoothing = 6f;

    void Start()
    {
        if (target == null) return;
        transform.position = DesiredPosition();
        transform.rotation = DesiredRotation();
    }

    void LateUpdate()
    {
        if (target == null) return;
        float dt = Time.deltaTime;
        transform.position = Vector3.Lerp(transform.position, DesiredPosition(), 1f - Mathf.Exp(-followSmoothing * dt));
        transform.rotation = Quaternion.Slerp(transform.rotation, DesiredRotation(), 1f - Mathf.Exp(-rotationSmoothing * dt));
    }

    Vector3 DesiredPosition()
    {
        Quaternion yaw = Quaternion.Euler(0f, target.eulerAngles.y, 0f);
        return target.position + yaw * offset;
    }

    Quaternion DesiredRotation()
    {
        Vector3 lookAt = target.position + Vector3.up * lookHeight;
        return Quaternion.LookRotation(lookAt - transform.position);
    }
}
