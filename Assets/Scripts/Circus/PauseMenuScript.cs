using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pauzes izvēlne Circus ainā.
// Esc – atver/aizver pauzi. Pauzē spēle apstājas (Time.timeScale = 0).
// Settings un Leaderboard atveras VIRS apturētās spēles (additive), un to
// "Back" poga atgriež atpakaļ pauzes logā – spēles stāvoklis nepazūd.
public class PauseMenuScript : MonoBehaviour
{
    [Tooltip("Pauzes logs (Canvas -> Buttons)")]
    public GameObject pausePanel;
    public KeyCode pauseKey = KeyCode.Escape;
    public SceneChangerScript sceneChanger;

    [Tooltip("Nav obligāti: objekti, ko paslēpt pauzes laikā")]
    public GameObject[] hideWhilePaused;

    public static PauseMenuScript Instance { get; private set; }
    public static bool IsPaused { get; private set; }

    [Tooltip("Cik tumšs ir fons pauzes laikā")]
    [Range(0f, 1f)] public float dimAmount = 0.55f;

    string overlayScene;   // atvērtā Settings/Leaderboard aina (vai null)
    GameObject dim;        // pelēcīgais fons aiz pauzes loga
    readonly List<GameObject> hiddenByPause = new List<GameObject>();
    bool busy;

    void Awake()
    {
        Instance = this;
        SetPaused(false);
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        IsPaused = false;
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (busy || !Input.GetKeyDown(pauseKey)) return;

        if (overlayScene != null) CloseOverlay();   // Esc Settings/Leaderboard logā = atpakaļ
        else TogglePause();
    }

    // ---------- Pauze ----------
    public void TogglePause() { SetPaused(!IsPaused); }
    public void Pause() { SetPaused(true); }
    public void Resume() { SetPaused(false); }

    void SetPaused(bool paused)
    {
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;

        if (pausePanel != null)
        {
            if (paused)
            {
                EnsureDim();
                HideOtherUI();
                dim.SetActive(true);
                pausePanel.SetActive(true);
            }
            else
            {
                pausePanel.SetActive(false);
                if (dim != null) dim.SetActive(false);
                RestoreOtherUI();
            }
        }
        if (hideWhilePaused != null)
            foreach (GameObject go in hideWhilePaused)
                if (go != null) go.SetActive(!paused);
    }

    // Pelēcīgs fons visa ekrāna platumā, tieši zem pauzes loga
    void EnsureDim()
    {
        if (dim != null) return;
        dim = new GameObject("PauseDim", typeof(RectTransform), typeof(Image));
        dim.transform.SetParent(pausePanel.transform.parent, false);
        RectTransform r = (RectTransform)dim.transform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        dim.GetComponent<Image>().color = new Color(0f, 0f, 0f, dimAmount);
        dim.transform.SetSiblingIndex(pausePanel.transform.GetSiblingIndex());
    }

    // Paslēpj pārējo spēles UI (vārdu, uzrakstus, kauliņa skaitli), kamēr ir pauze
    void HideOtherUI()
    {
        hiddenByPause.Clear();
        foreach (Transform child in pausePanel.transform.parent)
        {
            GameObject go = child.gameObject;
            if (go == pausePanel || go == dim || !go.activeSelf) continue;
            if (go.GetComponent<FadeScript>() != null) continue;   // aptumšošanas slānis paliek
            go.SetActive(false);
            hiddenByPause.Add(go);
        }
    }

    void RestoreOtherUI()
    {
        foreach (GameObject go in hiddenByPause)
            if (go != null) go.SetActive(true);
        hiddenByPause.Clear();
    }

    public void GoToMainMenu()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        if (sceneChanger != null) sceneChanger.ToMainMenu();
        else SceneManager.LoadScene(0);
    }

    // ---------- Settings / Leaderboard virs spēles ----------
    public void OpenSettings() { OpenOverlay("Settings"); }
    public void OpenLeaderboard() { OpenOverlay("Leaderboard"); }

    public void OpenOverlay(string sceneName)
    {
        if (busy || overlayScene != null) return;
        StartCoroutine(LoadOverlay(sceneName));
    }

    IEnumerator LoadOverlay(string sceneName)
    {
        busy = true;

        // Uz ielādes laiku izslēdzam savu EventSystem, lai nav "2 event systems" brīdinājuma
        EventSystem mine = EventSystem.current;
        if (mine != null) mine.gameObject.SetActive(false);

        SceneManager.sceneLoaded += HideFadeOnLoad;
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        if (op == null)   // aina nav Build Profiles sarakstā
        {
            SceneManager.sceneLoaded -= HideFadeOnLoad;
            if (mine != null) mine.gameObject.SetActive(true);
            busy = false;
            yield break;
        }
        while (!op.isDone) yield return null;
        SceneManager.sceneLoaded -= HideFadeOnLoad;

        Scene scene = SceneManager.GetSceneByName(sceneName);
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            // Lai nav divu EventSystem / AudioListener / kameru vienlaikus
            foreach (EventSystem es in root.GetComponentsInChildren<EventSystem>(true)) es.gameObject.SetActive(false);
            foreach (AudioListener l in root.GetComponentsInChildren<AudioListener>(true)) l.enabled = false;
            foreach (Camera c in root.GetComponentsInChildren<Camera>(true)) c.enabled = false;
            // Arī gaismas un efekti (Volume) – citādi tie papildus apgaismo spēles laukumu
            foreach (Light l in root.GetComponentsInChildren<Light>(true)) l.enabled = false;
            foreach (Behaviour b in root.GetComponentsInChildren<Behaviour>(true))
                if (b.GetType().Name == "Volume") b.enabled = false;

            // Atvērtā aina zīmējas virs spēles
            foreach (Canvas cv in root.GetComponentsInChildren<Canvas>(true))
            {
                if (!cv.isRootCanvas) continue;
                cv.renderMode = RenderMode.ScreenSpaceOverlay;
                cv.sortingOrder += 100;
            }
        }

        if (mine != null) mine.gameObject.SetActive(true);

        overlayScene = sceneName;
        if (pausePanel != null) pausePanel.SetActive(false);
        busy = false;
    }

    // Izsauc uzreiz pēc ielādes (pirms pirmā kadra) – atverot no pauzes, nav aptumšošanas (fade) un mākoņu
    void HideFadeOnLoad(Scene scene, LoadSceneMode mode)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (FadeScript f in root.GetComponentsInChildren<FadeScript>(true))
                f.gameObject.SetActive(false);
        // ...un bez mākoņiem – fons paliek pelēcīgā pauzes krāsā
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (CloudSpawner c in root.GetComponentsInChildren<CloudSpawner>(true))
                c.gameObject.SetActive(false);
    }

    // Izsauc SceneChangerScript, kad Settings/Leaderboard ainā spiež Back.
    // Atgriež true, ja tā bija virs spēles atvērta aina (un tā tiek aizvērta).
    public static bool CloseOverlayFrom(Scene scene)
    {
        if (Instance == null || Instance.overlayScene == null) return false;
        if (scene.name != Instance.overlayScene) return false;
        Instance.CloseOverlay();
        return true;
    }

    public void CloseOverlay()
    {
        if (busy || overlayScene == null) return;
        StartCoroutine(UnloadOverlay());
    }

    IEnumerator UnloadOverlay()
    {
        busy = true;
        AsyncOperation op = SceneManager.UnloadSceneAsync(overlayScene);
        if (op != null) while (!op.isDone) yield return null;

        overlayScene = null;
        if (pausePanel != null) pausePanel.SetActive(IsPaused);

        CursorScript cursor = FindFirstObjectByType<CursorScript>();
        if (cursor != null) cursor.DefaultCursor();
        busy = false;
    }
}
