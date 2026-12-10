using System.Collections;
using UnityEngine;

// Viena Don't Get Angry figūra: tēla bilde (PlayerPiece animācijām) + krāsains gredzens zem kājām.
// Atrodas uz tā paša objekta, kur PlayerPiece.
public class RicuRacuPiece : MonoBehaviour
{
    public int seat;          // krāsa / vieta uz laukuma (0 rozā, 1 zaļš, 2 dzeltens, 3 zils)
    public int index;         // figūras numurs 0..3 (arī vieta mājās)
    public int step = -1;     // -1 = mājās, 0..39 = aplis, 40..43 = finišs
    public PlayerPiece body;
    public Transform ring;

    [HideInInspector] public bool selectable;   // var izvēlēties šajā gājienā
    [HideInInspector] public bool hovered;      // pele virs figūras

    public bool InYard => step < 0;
    public bool OnTrack => step >= 0 && step <= RicuRacuBoard.LastTrackStep;
    public bool InFinish => step > RicuRacuBoard.LastTrackStep;

    float lift;   // figūra nedaudz paceļas, kad to var izvēlēties

    void LateUpdate()
    {
        if (ring == null || body == null) return;
        Vector3 feet = transform.position - Vector3.up * body.FeetOffset;

        // Gredzens pulsē, ja figūru var izvēlēties
        float s = 0.95f;
        if (hovered) s *= 1.3f;
        else if (selectable) s *= 1f + Mathf.Sin(Time.time * 7f) * 0.12f;
        ring.position = new Vector3(feet.x, feet.y - lift + 0.05f, feet.z);
        ring.localScale = new Vector3(s, 0.02f, s);
    }

    // Pacelšana, kad pele virs figūras (atgriežas pati)
    public void SetHover(bool on)
    {
        float target = on ? 0.15f : 0f;
        if (Mathf.Approximately(target, lift)) { hovered = on; return; }
        transform.position += Vector3.up * (target - lift);
        lift = target;
        hovered = on;
    }

    // Lēciens pa loku (no mājām uz startu, izsitot pretinieku, atpakaļ uz mājām)
    public IEnumerator JumpTo(Vector3 target, float height, float duration)
    {
        SetHover(false);
        body.FaceTowards(target);
        Vector3 start = transform.position;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float k = Mathf.Clamp01(t);
            Vector3 p = Vector3.Lerp(start, target, k);
            p.y += Mathf.Sin(k * Mathf.PI) * height;
            transform.position = p;
            yield return null;
        }
        transform.position = target;
    }
}
