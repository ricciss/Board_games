using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Riču raču uzstādīšanas rīki
public static class RicuRacuSetupTool
{
    const string CircusScene = "Assets/Scenes/Circus.unity";
    const string RicuRacuScene = "Assets/Scenes/RicuRacu.unity";
    const string Sky = "Assets/Customizable Skybox/Stylized Sky/Materials/Sunset2.mat";

    // ------------------------------------------------------------------
    //  1) MainMenu: spēles izvēles saraksts (Circus / Riču raču) tēla izvēles logā
    // ------------------------------------------------------------------
    [MenuItem("Tools/Riču raču/1. Pievienot spēles izvēli (MainMenu)")]
    public static void AddGameSelection()
    {
        ChooseCharacterScript ccs = Object.FindFirstObjectByType<ChooseCharacterScript>(FindObjectsInactive.Include);
        if (ccs == null || ccs.playerCountDropdown == null)
        {
            EditorUtility.DisplayDialog("Riču raču", "Atver MainMenu ainu (vajag ChooseCharacterScript ar Player Dropdown).", "OK");
            return;
        }

        Transform parent = ccs.playerCountDropdown.transform.parent;
        Transform existing = parent.Find("GameDropdown");
        GameObject go;
        if (existing != null) go = existing.gameObject;
        else
        {
            // Kopija no spēlētāju skaita saraksta – tāds pats izskats, skaņas un kursori
            go = Object.Instantiate(ccs.playerCountDropdown.gameObject, parent);
            go.name = "GameDropdown";
            Undo.RegisterCreatedObjectUndo(go, "Spēles izvēle");
        }

        RectTransform r = (RectTransform)go.transform;
        Undo.RecordObject(r, "Spēles izvēle");
        r.anchoredPosition = new Vector2(-120f, -240f);   // blakus Play pogai

        TMP_Dropdown dd = go.GetComponent<TMP_Dropdown>();
        Undo.RecordObject(dd, "Spēles izvēle");
        dd.ClearOptions();
        dd.AddOptions(new List<string> { "Circus", "Don't Get Angry" });
        dd.value = 0;

        Undo.RecordObject(ccs, "Spēles izvēle");
        ccs.gameDropdown = dd;
        EditorUtility.SetDirty(ccs);
        EditorSceneManager.MarkSceneDirty(ccs.gameObject.scene);
        Debug.Log("Spēles izvēle pievienota tēla izvēles logā. Saglabā ar Ctrl+S.");
    }

    // ------------------------------------------------------------------
    //  2) Jauna aina RicuRacu (no Circus: paliek pauze, skaņas, kursori, kauliņš)
    // ------------------------------------------------------------------
    [MenuItem("Tools/Riču raču/2. Izveidot Riču raču ainu")]
    public static void CreateRicuRacuScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(RicuRacuScene) == null)
        {
            if (!AssetDatabase.CopyAsset(CircusScene, RicuRacuScene))
            {
                Debug.LogError("Neizdevās nokopēt Circus ainu.");
                return;
            }
        }
        var scene = EditorSceneManager.OpenScene(RicuRacuScene, OpenSceneMode.Single);

        // Cirka laukums prom
        foreach (string n in new[] { "BoardPath", "CircusArena", "Ground", "SpawnPoint" })
        {
            GameObject g = GameObject.Find(n);
            if (g != null) Object.DestroyImmediate(g);
        }

        // Cirka spēles skripti prom (Riču raču būs savs)
        GameObject holder = GameObject.Find("ScriptHolder");
        if (holder != null)
        {
            BoardGameManager bgm = holder.GetComponent<BoardGameManager>();
            if (bgm != null) Object.DestroyImmediate(bgm);
            PlayerScript ps = holder.GetComponent<PlayerScript>();
            if (ps != null) Object.DestroyImmediate(ps);
        }

        // Saulrieta debesis
        Material sky = AssetDatabase.LoadAssetAtPath<Material>(Sky);
        if (sky != null)
        {
            RenderSettings.skybox = sky;
            DynamicGI.UpdateEnvironment();
        }

        // Kamera: slīpi no augšas uz laukuma centru
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.transform.position = new Vector3(0f, 13f, -11f);
            cam.transform.rotation = Quaternion.Euler(52f, 0f, 0f);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // Build Profiles sarakstā (beigās, lai nemainītos citu ainu numuri)
        List<EditorBuildSettingsScene> list = EditorBuildSettings.scenes.ToList();
        if (!list.Any(s => s.path == RicuRacuScene))
        {
            list.Add(new EditorBuildSettingsScene(RicuRacuScene, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        Debug.Log("Riču raču aina izveidota: " + RicuRacuScene + " (pievienota Build Profiles sarakstam).");
    }

    // ------------------------------------------------------------------
    //  4) Spēles loģika: RicuRacuGameManager uz ScriptHolder
    //     Tēli, fonts un UI bildes tiek paņemti no Circus ainas.
    // ------------------------------------------------------------------
    [MenuItem("Tools/Riču raču/4. Pievienot spēles loģiku")]
    public static void AddGameLogic()
    {
        var active = EditorSceneManager.GetActiveScene();
        if (active.name != "RicuRacu")
        {
            EditorUtility.DisplayDialog("Riču raču", "Vispirms atver RicuRacu ainu.", "OK");
            return;
        }
        RicuRacuBoard board = Object.FindFirstObjectByType<RicuRacuBoard>();
        if (board == null)
        {
            EditorUtility.DisplayDialog("Riču raču", "Nav laukuma. Vispirms palaid 3. Uzbūvēt laukumu.", "OK");
            return;
        }
        GameObject holder = GameObject.Find("ScriptHolder");
        if (holder == null)
        {
            EditorUtility.DisplayDialog("Riču raču", "Ainā nav ScriptHolder objekta.", "OK");
            return;
        }

        // Paņemam iestatījumus no cirka (atveram to uz brīdi blakus)
        var circus = EditorSceneManager.OpenScene(CircusScene, OpenSceneMode.Additive);
        PlayerScript ps = null;
        BoardGameManager bgm = null;
        foreach (GameObject r in circus.GetRootGameObjects())
        {
            if (ps == null) ps = r.GetComponentInChildren<PlayerScript>(true);
            if (bgm == null) bgm = r.GetComponentInChildren<BoardGameManager>(true);
        }
        GameObject[] prefabs = ps != null ? ps.playerPrefabs.ToArray() : new GameObject[0];
        TMP_FontAsset font = bgm != null ? bgm.font : null;
        Material textMat = bgm != null ? bgm.textMaterial : null;
        Sprite ribbon = bgm != null ? bgm.ribbonSprite : null;
        Sprite panel = bgm != null ? bgm.panelSprite : null;
        Sprite button = bgm != null ? bgm.buttonSprite : null;
        EditorSceneManager.CloseScene(circus, true);

        RicuRacuGameManager gm = holder.GetComponent<RicuRacuGameManager>();
        if (gm == null) gm = Undo.AddComponent<RicuRacuGameManager>(holder);
        Undo.RecordObject(gm, "Riču raču loģika");

        gm.board = board;
        gm.pieceHeight = 1.8f;
        gm.dice = Object.FindFirstObjectByType<DiceRollScript>();
        gm.playerPrefabs = prefabs;
        gm.canvas = Object.FindFirstObjectByType<Canvas>();
        gm.font = font;
        gm.textMaterial = textMat;
        gm.ribbonSprite = ribbon;
        gm.panelSprite = panel;
        gm.buttonSprite = button;
        gm.sceneChanger = holder.GetComponent<SceneChangerScript>();
        gm.sounds = holder.GetComponent<SoundEffectScript>();
        gm.cursor = holder.GetComponent<CursorScript>();

        string[] mats = { "Strawberry", "Mint", "Lemon", "Blueberry" };
        gm.seatMaterials = new Material[4];
        for (int i = 0; i < 4; i++)
            gm.seatMaterials[i] = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/RicuRacu/" + mats[i] + ".mat");
        gm.highlightMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/RicuRacu/Gold.mat");

        EditorUtility.SetDirty(gm);
        EditorSceneManager.MarkSceneDirty(active);
        Debug.Log("Riču raču spēles loģika pievienota (" + prefabs.Length + " tēli). Saglabā ar Ctrl+S.");
    }
}
