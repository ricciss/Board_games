using UnityEngine;

// Peldoša dekorācija: viegli šūpojas augšā/lejā un lēni griežas
public class Floating : MonoBehaviour
{
    public float bobHeight = 0.3f;
    public float bobSpeed = 0.6f;
    public float spinSpeed = 15f;   // grādi sekundē (ap vertikālo asi)

    Vector3 basePos;
    float offset;

    void Start()
    {
        basePos = transform.position;
        offset = Random.Range(0f, 10f);
    }

    void Update()
    {
        transform.position = basePos + Vector3.up * Mathf.Sin((Time.time + offset) * bobSpeed * Mathf.PI * 2f) * bobHeight;
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }
}
