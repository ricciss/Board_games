using System.Collections;
using UnityEngine;

// Spēlētāja figūra uz laukuma: kustība pa laukumiem + animācijas (idle / walk / run).
// Pievieno BoardGameManager automātiski katram tēlam.
public class PlayerPiece : MonoBehaviour
{
    public string playerName;
    public bool isHuman;
    public int characterIndex;
    public int tileIndex;
    public bool skipNextTurn;
    public int badTiles;   // cik reizes uzkāpa uz slikta laukuma (punktiem)

    [Header("Kustība")]
    public float walkStepTime = 0.38f;
    public float runStepTime = 0.22f;
    public float hopHeight = 0.25f;
    [Tooltip("Tēla augstums uz laukuma (pasaules vienībās)")]
    public float targetHeight = 1.3f;
    [Tooltip("Vai tēla bilde pēc noklusējuma skatās pa labi")]
    public bool spriteFacesRight = true;

    Animator animator;
    SpriteRenderer sprite;
    Camera cam;

    // Attālums no tēla centra līdz kājām – lai stāv tieši uz laukuma
    public float FeetOffset { get; private set; }

    void Awake()
    {
        animator = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
        if (sprite != null)
        {
            // Visi tēli vienā augstumā, lai labi redzami uz laukuma
            float h = sprite.bounds.size.y;
            if (h > 0.01f && targetHeight > 0f) transform.localScale *= targetHeight / h;
            FeetOffset = Mathf.Max(0f, transform.position.y - sprite.bounds.min.y);
        }
    }

    void LateUpdate()
    {
        // Bilde vienmēr pagriezta pret kameru
        if (cam == null) cam = Camera.main;
        if (cam != null) transform.rotation = cam.transform.rotation;
    }

    // ---------- Animācijas ----------
    public void PlayIdle() { SetAnim(true, false, false); }
    public void PlayWalk() { SetAnim(false, true, false); }
    public void PlayRun() { SetAnim(false, false, true); }

    void SetAnim(bool idle, bool walk, bool run)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        animator.SetBool("idle", idle);
        animator.SetBool("walk", walk);
        animator.SetBool("run", run);
    }

    // ---------- Kustība ----------
    public void FaceTowards(Vector3 worldTarget)
    {
        if (sprite == null) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        float dx = cam.WorldToScreenPoint(worldTarget).x - cam.WorldToScreenPoint(transform.position).x;
        if (Mathf.Abs(dx) < 1f) return;
        bool goingRight = dx > 0f;
        sprite.flipX = spriteFacesRight ? !goingRight : goingRight;
    }

    // Viens lēciens uz nākamo laukumu
    public IEnumerator HopTo(Vector3 target, bool run)
    {
        FaceTowards(target);
        Vector3 start = transform.position;
        float duration = run ? runStepTime : walkStepTime;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float k = Mathf.Clamp01(t);
            Vector3 p = Vector3.Lerp(start, target, Mathf.SmoothStep(0f, 1f, k));
            p.y += Mathf.Sin(k * Mathf.PI) * hopHeight;
            transform.position = p;
            yield return null;
        }
        transform.position = target;
    }

    // Mierīga pārbīde (piem., kad uz laukuma sastājas vairāki tēli)
    public IEnumerator SlideTo(Vector3 target, float duration)
    {
        Vector3 start = transform.position;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            transform.position = Vector3.Lerp(start, target, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)));
            yield return null;
        }
        transform.position = target;
    }
}
