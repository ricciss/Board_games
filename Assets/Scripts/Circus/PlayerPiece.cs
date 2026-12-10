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
    [Tooltip("Sekundes vienam laukumam ejot (lēnāk = labāk redzama Walk animācija)")]
    public float walkStepTime = 0.65f;
    [Tooltip("Sekundes vienam laukumam skrienot")]
    public float runStepTime = 0.33f;
    [Tooltip("Neliela šūpošanās augšā/lejā ejot (0 = nekādas)")]
    public float stepBob = 0.04f;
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

    // Maina tēla augstumu (piem., mazākas figūras Don't Get Angry spēlē)
    public void SetHeight(float height)
    {
        if (sprite == null || height <= 0f) return;
        float h = sprite.bounds.size.y;
        if (h <= 0.01f) return;
        transform.localScale *= height / h;
        targetHeight = height;
        FeetOffset = Mathf.Max(0f, transform.position.y - sprite.bounds.min.y);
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

    // Īpašās animācijas (no tēla bildēm): Hurt – sliktais laukums, Happy – labais laukums, Victory – uzvara
    public void PlayHurt() { PlaySpecial("Hurt"); }
    public void PlayHappy() { PlaySpecial("Happy"); }
    public void PlayVictory() { PlaySpecial("Victory"); }

    void PlaySpecial(string state)
    {
        SetAnim(true, false, false);   // pēc Hurt/Happy tēls atgriežas Idle
        if (animator != null && animator.runtimeAnimatorController != null &&
            animator.HasState(0, Animator.StringToHash(state)))
            animator.Play(state, 0, 0f);
    }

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

    // Viens solis uz nākamo laukumu: vienmērīga iešana (bez lēciena), lai labi redzama Walk/Run animācija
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
            Vector3 p = Vector3.Lerp(start, target, k);
            p.y += Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2f)) * stepBob;   // divi mazi soļi uz laukumu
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
