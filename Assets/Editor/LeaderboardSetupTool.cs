using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools -> Board Game -> Sakārtot Leaderboard ainu
// Ievelk tēlu bildes, medaļas, sakārto tabulas izmēru un pievieno punktu paskaidrojumu. Atsaukt: Ctrl+Z.
public static class LeaderboardSetupTool
{
    const string GuiSheet = "Assets/Sprites/2D Casual UI/Sprite/GUI.png";

    [MenuItem("Tools/Board Game/Sakārtot Leaderboard ainu")]
    public static void Run()
    {
        LeaderboardScript lb = Object.FindFirstObjectByType<LeaderboardScript>();
        if (lb == null)
        {
            EditorUtility.DisplayDialog("Leaderboard", "Atver Leaderboard ainu (vajag LeaderboardScript).", "OK");
            return;
        }
        Undo.RecordObject(lb, "Leaderboard");

        // Medaļas
        Dictionary<string, Sprite> gui = new Dictionary<string, Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(GuiSheet))
            if (o is Sprite s) gui[s.name] = s;
        lb.medals = new Sprite[3];
        gui.TryGetValue("GUI_4", out lb.medals[0]);
        gui.TryGetValue("GUI_5", out lb.medals[1]);
        gui.TryGetValue("GUI_6", out lb.medals[2]);

        // Tēlu bildes no prefabiem (tā pati secība kā izvēlnē)
        string[] prefabs = { "EvilMan", "FallenAngel1", "FallenAngel2", "Golem", "Orc", "Warrior1", "Warrior2" };
        lb.characterSprites = new Sprite[prefabs.Length];
        for (int i = 0; i < prefabs.Length; i++)
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + prefabs[i] + "Player.prefab");
            SpriteRenderer sr = go != null ? go.GetComponent<SpriteRenderer>() : null;
            lb.characterSprites[i] = sr != null ? sr.sprite : null;
        }

        // Tabula: 7 rindas ietilpst starp lenti un pogām
        lb.maxRows = 7;
        lb.rowHeight = 58f;
        lb.rowSpacing = 8f;
        if (lb.font == null) lb.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Cooper Black Regular SDF.asset");

        if (lb.table != null)
        {
            Undo.RecordObject(lb.table, "Leaderboard");
            lb.table.anchoredPosition = new Vector2(lb.table.anchoredPosition.x, 25f);

            // Paskaidrojums par punktiem zem tabulas
            Transform parent = lb.table.parent;
            Transform info = parent.Find("ScoreInfo");
            if (info == null)
            {
                GameObject go = new GameObject("ScoreInfo", typeof(RectTransform), typeof(TextMeshProUGUI));
                Undo.RegisterCreatedObjectUndo(go, "Leaderboard");
                go.transform.SetParent(parent, false);
                info = go.transform;
            }
            RectTransform r = (RectTransform)info;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(lb.table.sizeDelta.x, 36f);
            r.anchoredPosition = new Vector2(lb.table.anchoredPosition.x, -272f);
            TextMeshProUGUI t = info.GetComponent<TextMeshProUGUI>();
            Undo.RecordObject(t, "Leaderboard");
            t.font = lb.font;
            t.text = "Score: progress, win, time bonus, bad tiles";
            t.fontSize = 24f;
            t.enableAutoSizing = true;
            t.fontSizeMin = 14f;
            t.fontSizeMax = 24f;
            t.alignment = TextAlignmentOptions.Center;
            t.color = lb.textColor;
            t.raycastTarget = false;
            lb.scoreInfoText = t;
        }

        EditorUtility.SetDirty(lb);
        EditorSceneManager.MarkSceneDirty(lb.gameObject.scene);
        Debug.Log("Leaderboard aina sakārtota. Saglabā ar Ctrl+S.");
    }
}
