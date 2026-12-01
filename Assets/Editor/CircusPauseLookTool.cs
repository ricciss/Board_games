using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Tools -> Board Game -> Sakārtot pauzes izskatu
// 1) Pauzes logam izslēdz šūpošanos (JiggleScript)
// 2) CONTINUE / MAIN MENU / PAUSED tekstiem pieliek tumšu kontūru + ēnu (kā bilžu pogām)
// 3) Izņem pelēkās testa pogas "To Menu" un "Load Data"
// Atsaukt: Ctrl+Z
public static class CircusPauseLookTool
{
    const string OutlineMatPath = "Assets/Fonts/PauseText Outline.mat";

    [MenuItem("Tools/Board Game/Sakārtot pauzes izskatu")]
    public static void Run()
    {
        Canvas canvas = null;
        foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.isRootCanvas && c.transform.Find("Buttons") != null) { canvas = c; break; }
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Pauze", "Atver Circus ainu (vajag Canvas -> Buttons).", "OK");
            return;
        }
        GameObject panel = canvas.transform.Find("Buttons").gameObject;

        // 1) Bez šūpošanās
        JiggleScript jiggle = panel.GetComponent<JiggleScript>();
        if (jiggle != null)
        {
            Undo.RecordObject(jiggle, "Pauzes izskats");
            jiggle.enabled = false;
            EditorUtility.SetDirty(jiggle);
        }

        // 2) Kontūra tekstiem
        int texts = 0;
        foreach (TMP_Text t in panel.GetComponentsInChildren<TMP_Text>(true))
        {
            Material mat = GetOutlineMaterial(t);
            if (mat == null) continue;
            Undo.RecordObject(t, "Pauzes izskats");
            t.fontSharedMaterial = mat;
            EditorUtility.SetDirty(t);
            texts++;
        }

        // 3) Testa pogas prom
        int removed = 0;
        foreach (string n in new[] { "ToMainMenu", "LoadData" })
        {
            Transform t = canvas.transform.Find(n);
            if (t != null) { Undo.DestroyObjectImmediate(t.gameObject); removed++; }
        }

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Debug.Log("Pauzes izskats: šūpošanās izslēgta, kontūra " + texts + " tekstiem, izņemtas " + removed + " testa pogas. Saglabā ar Ctrl+S.");
    }

    // Kopija no fonta materiāla ar tumšu kontūru un ēnu (citus tekstus neietekmē)
    static Material GetOutlineMaterial(TMP_Text t)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(OutlineMatPath);
        if (mat != null && t.font != null && mat.mainTexture == t.font.material.mainTexture) return mat;
        if (t.font == null) return null;

        mat = new Material(t.font.material);
        mat.name = "PauseText Outline";
        mat.SetFloat("_FaceDilate", 0.35f);     // resnāki burti (kontūra tos citādi notievina)
        mat.SetFloat("_OutlineWidth", 0.2f);
        mat.SetColor("_OutlineColor", new Color(0.22f, 0.22f, 0.22f, 1f));
        mat.EnableKeyword("OUTLINE_ON");
        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.45f));
        mat.SetFloat("_UnderlayOffsetX", 0.25f);
        mat.SetFloat("_UnderlayOffsetY", -0.45f);
        mat.SetFloat("_UnderlayDilate", 0.45f);
        mat.SetFloat("_UnderlaySoftness", 0.15f);

        if (AssetDatabase.LoadAssetAtPath<Material>(OutlineMatPath) != null) AssetDatabase.DeleteAsset(OutlineMatPath);
        AssetDatabase.CreateAsset(mat, OutlineMatPath);
        return mat;
    }
}
