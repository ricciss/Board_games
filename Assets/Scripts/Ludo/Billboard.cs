using UnityEngine;

// Dekorācija (2D bilde) vienmēr pagriezta pret kameru.
// Objekta punkts ir pie "kājām", tāpēc, sasverot pret kameru, bilde paliek uz zemes.
public class Billboard : MonoBehaviour
{
    [Range(0f, 1f)]
    [Tooltip("0 – stāv taisni, 1 – pilnībā pret kameru")]
    public float lean = 0.55f;

    Camera cam;

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        Vector3 full = transform.position - cam.transform.position;
        Vector3 flat = new Vector3(full.x, 0f, full.z);
        if (flat.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.Slerp(Quaternion.LookRotation(flat), Quaternion.LookRotation(full), lean);
    }
}
