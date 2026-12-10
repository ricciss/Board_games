using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Riču raču (Ludo) uzstādīšanas rīki
public static class LudoSetupTool
{
    const string CircusScene = "Assets/Scenes/Circus.unity";
    const string LudoScene = "Assets/Scenes/Ludo.unity";
    const string Sky = "Assets/Customizable Skybox/Stylized Sky/Materials/Sunset2.mat";

    // ------------------------------------------------------------------
    //  1) MainMenu: spēles izvēles saraksts (Circus / Ludo) tēla izvēles logā
    // ------------------------------------------------------------------
    [MenuItem("Tools/Ludo/1. Pievienot spēles izvēli (MainMenu)")]
    public static void AddGameSelection()
    {
        ChooseCharacterScript ccs = Object.FindFirstObjectByType<ChooseCharacterScript>(FindObjectsInactive.Include);
        if (ccs == null || ccs.playerCountDropdown == null)
        {
            EditorUtility.DisplayDialog("Ludo", "Atver MainMenu ainu (vajag ChooseCharacterScript ar Player Dropdown).", "OK");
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
        dd.AddOptions(new List<string> { "Circus", "Ludo" });
        dd.value = 0;

        Undo.RecordObject(ccs, "Spēles izvēle");
        ccs.gameDropdown = dd;
        EditorUtility.SetDirty(ccs);
        EditorSceneManager.MarkSceneDirty(ccs.gameObject.scene);
        Debug.Log("Spēles izvēle pievienota tēla izvēles logā. Saglabā ar Ctrl+S.");
    }

    // ------------------------------------------------------------------
    //  2) Jauna aina Ludo (no Circus: paliek pauze, skaņas, kursori, kauliņš)
    // ------------------------------------------------------------------
    [MenuItem("Tools/Ludo/2. Izveidot Ludo ainu")]
    public static void CreateLudoScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LudoScene) == null)
        {
            if (!AssetDatabase.CopyAsset(CircusScene, LudoScene))
            {
                Debug.LogError("Neizdevās nokopēt Circus ainu.");
                return;
            }
        }
        var scene = EditorSceneManager.OpenScene(LudoScene, OpenSceneMode.Single);

        // Cirka laukums prom
        foreach (string n in new[] { "BoardPath", "CircusArena", "Ground", "SpawnPoint" })
        {
            GameObject g = GameObject.Find(n);
            if (g != null) Object.DestroyImmediate(g);
        }

        // Cirka spēles skripti prom (Ludo būs savs)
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
        if (!list.Any(s => s.path == LudoScene))
        {
            list.Add(new EditorBuildSettingsScene(LudoScene, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        Debug.Log("Ludo aina izveidota: " + LudoScene + " (pievienota Build Profiles sarakstam).");
    }
}
