using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Tools -> Board Game -> Salabot pogu skaņas Circus ainā
// Pogām no jauna piesaista hover/klikšķa skaņas un kursorus (vecās saites bija "None",
// jo pogas tika kopētas no citas ainas) un pievieno trūkstošo kauliņa skaņu. Atsaukt: Ctrl+Z.
public static class CircusSoundsTool
{
    const string DiceSoundPath = "Assets/Sounds/ShakingDice.mp3";

    [MenuItem("Tools/Board Game/Salabot pogu skaņas Circus ainā")]
    public static void Run()
    {
        GameObject holder = GameObject.Find("ScriptHolder");
        SoundEffectScript sfx = holder != null ? holder.GetComponent<SoundEffectScript>() : null;
        CursorScript cursor = holder != null ? holder.GetComponent<CursorScript>() : null;
        if (sfx == null || cursor == null)
        {
            EditorUtility.DisplayDialog("Skaņas", "Atver Circus ainu (vajag ScriptHolder ar SoundEffectScript un CursorScript).", "OK");
            return;
        }

        // Trūkstošā kauliņa skaņa (3. skaņa, tāpat kā izvēlnē)
        Undo.RecordObject(sfx, "Skaņas");
        List<AudioClip> clips = new List<AudioClip>(sfx.audioClips ?? new AudioClip[0]);
        AudioClip dice = AssetDatabase.LoadAssetAtPath<AudioClip>(DiceSoundPath);
        while (clips.Count < 3) clips.Add(null);
        if (clips[2] == null && dice != null) clips[2] = dice;
        sfx.audioClips = clips.ToArray();
        EditorUtility.SetDirty(sfx);

        // Visas pogas Canvas iekšā (arī paslēptajā pauzes logā)
        int fixedCount = 0;
        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!canvas.isRootCanvas) continue;
            foreach (Selectable sel in canvas.GetComponentsInChildren<Selectable>(true))
            {
                if (sel is Scrollbar) continue;
                if (sel.name == "ResetDice") continue;   // kauliņa bilde vairs nav poga
                AddSounds(sel.gameObject, sfx, cursor);
                fixedCount++;
            }
        }

        EditorSceneManager.MarkSceneDirty(holder.scene);
        Debug.Log("Skaņas salabotas " + fixedCount + " pogām. Saglabā ainu ar Ctrl+S.");
    }

    // Tieši tāpat kā izvēlnes pogām
    static void AddSounds(GameObject go, SoundEffectScript sfx, CursorScript cursor)
    {
        EventTrigger trigger = go.GetComponent<EventTrigger>();
        if (trigger == null) trigger = Undo.AddComponent<EventTrigger>(go);
        Undo.RecordObject(trigger, "Skaņas");
        trigger.triggers.Clear();

        Add(trigger, EventTriggerType.PointerEnter, cursor.OnButtonCursor, sfx.Hover);
        Add(trigger, EventTriggerType.PointerExit, cursor.DefaultCursor);
        Add(trigger, EventTriggerType.PointerDown, cursor.ClickedButtonCursor, sfx.Click);
        Add(trigger, EventTriggerType.PointerUp, cursor.OnButtonCursor);
        EditorUtility.SetDirty(trigger);
    }

    static void Add(EventTrigger trigger, EventTriggerType type, params UnityAction[] actions)
    {
        EventTrigger.Entry e = new EventTrigger.Entry { eventID = type };
        foreach (UnityAction a in actions)
            UnityEventTools.AddVoidPersistentListener(e.callback, a);
        trigger.triggers.Add(e);
    }
}
