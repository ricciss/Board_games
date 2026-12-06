using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Tools -> Board Game -> Pievienot tēlu animācijas
// No tēlu bildēm (kadriem) izveido animāciju klipus Hurt un Victory, pievieno tos
// Animator Controlleriem un Warrior tēliem nomaina Walk/Run uz sānskata kadriem.
public static class CharacterAnimationsTool
{
    const string Chars = "Assets/Sprites/Characters/";
    const string AnimFolder = "Assets/Animation/Sprite/";

    class Character
    {
        public string name, controller, folder, hurt, victory;
        public string walk, walkClip, run, runClip;   // tikai Warrior
    }

    static readonly Character[] All =
    {
        new Character { name = "EvilMan",      controller = "EvilManPlayer",      folder = "EvilMan",                        hurt = "Hurt", victory = "Slashing" },
        new Character { name = "FallenAngel1", controller = "FallenAngel1Player", folder = "FallenAngel/Fallen_Angels_1",    hurt = "Hurt", victory = "Slashing" },
        new Character { name = "FallenAngel2", controller = "FallenAngel2Player", folder = "FallenAngel/Fallen_Angels_2",    hurt = "Hurt", victory = "Slashing" },
        new Character { name = "Golem",        controller = "GolemPlayer",        folder = "Golem",                          hurt = "Hurt", victory = "Slashing" },
        new Character { name = "Orc",          controller = "OrcPlayer",          folder = "Orc",                            hurt = "Hurt", victory = "Slashing" },
        new Character { name = "Warrior1",     controller = "Warrior1Player",     folder = "Warrior/Right_Side/Warrior_clothes_1", hurt = "Hurt", victory = "Attack_1",
                        walk = "Walk", walkClip = "Warrior1WalkS", run = "Run", runClip = "Warrior1Run" },
        new Character { name = "Warrior2",     controller = "Warrior2Player",     folder = "Warrior/Right_Side/Warrior_clothes_2", hurt = "Hurt", victory = "Attack_1",
                        walk = "Walk", walkClip = "Warrior2WalkS", run = "Run", runClip = "Warrior2RunS" },
    };

    [MenuItem("Tools/Board Game/Pievienot tēlu animācijas")]
    public static void Run()
    {
        // 1) Visi vajadzīgie kadri jāimportē kā Sprite (dažas mapes bija parastas tekstūras)
        List<string> folders = new List<string>();
        foreach (Character c in All)
        {
            folders.Add(Chars + c.folder + "/" + c.hurt);
            folders.Add(Chars + c.folder + "/" + c.victory);
            if (c.walk != null) folders.Add(Chars + c.folder + "/" + c.walk);
            if (c.run != null) folders.Add(Chars + c.folder + "/" + c.run);
        }
        int converted = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string f in folders)
                foreach (string png in Frames(f))
                {
                    TextureImporter ti = AssetImporter.GetAtPath(png) as TextureImporter;
                    if (ti == null) continue;
                    if (ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Single) continue;
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.spritePixelsPerUnit = 100;
                    ti.alphaIsTransparency = true;
                    ti.mipmapEnabled = false;
                    ti.SaveAndReimport();
                    converted++;
                }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
        AssetDatabase.Refresh();

        // 2) Klipi un Animator stāvokļi
        int done = 0;
        foreach (Character c in All)
        {
            AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimFolder + c.controller + ".controller");
            if (ctrl == null) { Debug.LogWarning("Nav controllera: " + c.controller); continue; }

            AnimationClip hurt = MakeClip(AnimFolder + c.name + "Hurt.anim", Chars + c.folder + "/" + c.hurt, 24f, false);
            AnimationClip victory = MakeClip(AnimFolder + c.name + "Victory.anim", Chars + c.folder + "/" + c.victory, 20f, true);

            // Warrior: iešana un skriešana no sāniem
            if (c.walk != null) MakeClip(AnimFolder + c.walkClip + ".anim", Chars + c.folder + "/" + c.walk, 30f, true);
            if (c.run != null) MakeClip(AnimFolder + c.runClip + ".anim", Chars + c.folder + "/" + c.run, 30f, true);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState idle = sm.defaultState;

            // Hurt: nospēlē vienreiz un atgriežas Idle
            SetupState(sm, "Hurt", hurt, idle, new Vector3(300f, 200f, 0f));
            // Happy: uzvaras kustība vienreiz (piem. AGAIN laukums) un atpakaļ Idle
            SetupState(sm, "Happy", victory, idle, new Vector3(300f, -200f, 0f));
            // Victory: uzvaras kustība atkārtojas (spēles beigās)
            SetupState(sm, "Victory", victory, null, new Vector3(800f, 0f, 0f));

            EditorUtility.SetDirty(ctrl);
            done++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Animācijas pievienotas " + done + " tēliem (kā Sprite pārveidoti " + converted + " kadri).");
    }

    static IEnumerable<string> Frames(string folder)
    {
        string full = Path.Combine(Directory.GetCurrentDirectory(), folder);
        if (!Directory.Exists(full)) { Debug.LogWarning("Nav mapes: " + folder); return new string[0]; }
        return Directory.GetFiles(full, "*.png").Select(p => folder + "/" + Path.GetFileName(p)).OrderBy(p => p);
    }

    static AnimationClip MakeClip(string path, string folder, float fps, bool loop)
    {
        List<Sprite> sprites = new List<Sprite>();
        foreach (string png in Frames(folder))
        {
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(png);
            if (s != null) sprites.Add(s);
        }
        if (sprites.Count == 0) { Debug.LogWarning("Nav kadru: " + folder); return null; }

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        bool isNew = clip == null;
        if (isNew) clip = new AnimationClip();
        clip.frameRate = fps;

        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[sprites.Count + 1];
        for (int i = 0; i < sprites.Count; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = sprites[i] };
        // Pēdējais kadrs paliek redzams visu savu laiku
        keys[sprites.Count] = new ObjectReferenceKeyframe { time = sprites.Count / fps, value = sprites[sprites.Count - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (isNew) AssetDatabase.CreateAsset(clip, path);
        else EditorUtility.SetDirty(clip);
        return clip;
    }

    static void SetupState(AnimatorStateMachine sm, string name, AnimationClip clip, AnimatorState returnTo, Vector3 pos)
    {
        AnimatorState state = null;
        foreach (ChildAnimatorState cs in sm.states)
            if (cs.state.name == name) state = cs.state;
        if (state == null) state = sm.AddState(name, pos);

        state.motion = clip;
        foreach (AnimatorStateTransition t in state.transitions.ToArray()) state.RemoveTransition(t);

        if (returnTo != null)
        {
            AnimatorStateTransition back = state.AddTransition(returnTo);
            back.hasExitTime = true;
            back.exitTime = 1f;
            back.duration = 0f;
            back.hasFixedDuration = true;
        }
    }
}
