using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Tools -> Board Game -> Uzstādīt pauzi Circus ainā
// Uzliek PauseMenuScript, savieno pauzes pogas un paslēpj pauzes logu. Atsaukt: Ctrl+Z.
public static class CircusPauseSetupTool
{
    [MenuItem("Tools/Board Game/Uzstādīt pauzi Circus ainā")]
    public static void Run()
    {
        Canvas canvas = null;
        foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.isRootCanvas && c.transform.Find("Buttons") != null) { canvas = c; break; }

        GameObject holder = GameObject.Find("ScriptHolder");
        if (canvas == null || holder == null)
        {
            EditorUtility.DisplayDialog("Pauze", "Atver Circus ainu (vajag Canvas -> Buttons un ScriptHolder).", "OK");
            return;
        }

        GameObject panel = canvas.transform.Find("Buttons").gameObject;

        PauseMenuScript pause = holder.GetComponent<PauseMenuScript>();
        if (pause == null) pause = Undo.AddComponent<PauseMenuScript>(holder);
        Undo.RecordObject(pause, "Pauze");
        pause.pausePanel = panel;
        pause.sceneChanger = holder.GetComponent<SceneChangerScript>();
        EditorUtility.SetDirty(pause);

        int wired = 0;
        wired += Wire(panel, new[] { "ContinurButton", "ContinueButton" }, pause.Resume);
        wired += Wire(panel, new[] { "LeaderboardButton" }, pause.OpenLeaderboard);
        wired += Wire(panel, new[] { "SettingsButton" }, pause.OpenSettings);
        wired += Wire(panel, new[] { "MenuButton", "MainMenuButton" }, pause.GoToMainMenu);

        // Dekorācijas (piem. "PAUSED" virsraksts) nedrīkst aizsegt pogas no klikšķiem
        int decor = 0;
        foreach (Transform child in panel.transform)
        {
            if (child.GetComponent<Selectable>() != null) continue;
            foreach (Graphic g in child.GetComponentsInChildren<Graphic>(true))
            {
                if (!g.raycastTarget) continue;
                Undo.RecordObject(g, "Pauze");
                g.raycastTarget = false;
                EditorUtility.SetDirty(g);
                decor++;
            }
        }
        if (decor > 0) Debug.Log("Pauze: " + decor + " dekorācijām izslēgts Raycast Target (tās aizsedza pogas).");

        // Pauzes logs spēles sākumā paslēpts
        Undo.RecordObject(panel, "Pauze");
        panel.SetActive(false);

        EditorSceneManager.MarkSceneDirty(holder.scene);
        Debug.Log("Pauze uzstādīta: savienotas " + wired + " pogas. Saglabā ainu ar Ctrl+S.");
    }

    // Aizstāj pogas OnClick ar vienu jaunu funkciju (Event Trigger skaņas paliek)
    static int Wire(GameObject panel, string[] names, UnityAction action)
    {
        Transform t = null;
        foreach (string n in names)
        {
            t = panel.transform.Find(n);
            if (t != null) break;
        }
        if (t == null) { Debug.LogWarning("Pauze: neatradu pogu " + names[0]); return 0; }

        Button b = t.GetComponent<Button>();
        if (b == null) return 0;

        Undo.RecordObject(b, "Pauze");
        for (int i = b.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(b.onClick, i);
        UnityEventTools.AddVoidPersistentListener(b.onClick, action);
        EditorUtility.SetDirty(b);
        return 1;
    }
}
