using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools -> Board Game -> Uzbūvēt spēles laukumu
// Izveido 40 laukumu apli ap galdu, uzstāda kameru un BoardGameManager. Atsaukt: Ctrl+Z.
// Tools -> Board Game -> Atjaunot laukumu izskatu – ja Inspector logā nomainīji laukuma tipu.
public static class BoardBuilderTool
{
    const int TileCount = 40;            // 10 katrā malā
    const float HalfSize = 6.5f;         // apļa "rādiuss" no galda centra
    const float TileSize = 1.1f;          // starp laukumiem paliek sprauga
    const float TileHeight = 0.6f;        // biezi akmens bloki
    const float TileY = 0.95f;            // peld virs ūdens (ūdens virsma y = 0.5)

    const string Tex = "Assets/Game Buffs/Free Stylized Textures/Textures/";
    const string GuiSheet = "Assets/Sprites/2D Casual UI/Sprite/GUI.png";

    // Labie un sliktie laukumi (indekss -> tips)
    static readonly Dictionary<int, TileType> Special = new Dictionary<int, TileType>
    {
        { 5, TileType.Boost }, { 18, TileType.Boost }, { 30, TileType.Boost },
        { 12, TileType.ExtraRoll }, { 26, TileType.ExtraRoll },
        { 9, TileType.Trap }, { 23, TileType.Trap }, { 36, TileType.Trap },
        { 15, TileType.SkipTurn }, { 29, TileType.SkipTurn },
    };

    [MenuItem("Tools/Board Game/Uzbūvēt spēles laukumu")]
    public static void Build()
    {
        BoardGameManagerSetup(out BoardGameManager manager);
        if (manager == null) return;

        // Vecais laukums prom
        GameObject old = GameObject.Find("BoardPath");
        if (old != null) Undo.DestroyObjectImmediate(old);

        GameObject path = new GameObject("BoardPath");
        Undo.RegisterCreatedObjectUndo(path, "Spēles laukums");

        SetupCamera();
        SetupEnvironment();

        for (int i = 0; i < TileCount; i++)
        {
            // Laukums = tukšs objekts ar BoardTile + bērni "Block" (kubs) un "Label" (uzraksts)
            GameObject tile = new GameObject("Tile " + i.ToString("00"));
            tile.transform.SetParent(path.transform, false);
            tile.transform.position = TilePosition(i);

            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = "Block";
            block.transform.SetParent(tile.transform, false);
            block.transform.localScale = new Vector3(TileSize, TileHeight, TileSize);
            Object.DestroyImmediate(block.GetComponent<Collider>());   // lai netraucē kauliņam

            BoardTile bt = tile.AddComponent<BoardTile>();
            bt.standHeight = TileHeight / 2f;
            bt.type = i == 0 ? TileType.Start
                    : i == TileCount - 1 ? TileType.Finish
                    : Special.TryGetValue(i, out TileType t) ? t : TileType.Normal;
            bt.amount = 3;

            ApplyLook(bt);
        }

        manager.boardPath = path.transform;
        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(path.scene);
        Debug.Log("Spēles laukums uzbūvēts: " + TileCount + " laukumi. Saglabā ainu ar Ctrl+S.");
    }

    [MenuItem("Tools/Board Game/Atjaunot laukumu izskatu")]
    public static void Refresh()
    {
        int n = 0;
        foreach (BoardTile t in Object.FindObjectsByType<BoardTile>(FindObjectsSortMode.None))
        {
            Undo.RegisterFullObjectHierarchyUndo(t.gameObject, "Laukumu izskats");
            ApplyLook(t);
            n++;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Atjaunots " + n + " laukumu izskats.");
    }

    // Kvadrātveida aplis: priekšējā mala no kreisās uz labo, tad uz aizmuguri utt.
    static Vector3 TilePosition(int i)
    {
        int side = i / 10;
        float t = (i % 10) / 10f;
        float a = -HalfSize + t * HalfSize * 2f;
        float x, z;
        switch (side)
        {
            case 0: x = a; z = -HalfSize; break;          // priekša →
            case 1: x = HalfSize; z = a; break;           // labā mala ↑
            case 2: x = -a; z = HalfSize; break;          // aizmugure ←
            default: x = -HalfSize; z = -a; break;        // kreisā mala ↓
        }
        return new Vector3(x, TileY, z);
    }

    static void ApplyLook(BoardTile bt)
    {
        string mat;
        Color labelColor = Color.white;
        switch (bt.type)
        {
            case TileType.Start:
            case TileType.Finish: mat = "Marble_Surface_20"; break;
            case TileType.Boost:
            case TileType.ExtraRoll: mat = "Crystal_Surface_1"; labelColor = new Color(0.55f, 1f, 0.45f); break;
            case TileType.Trap:
            case TileType.SkipTurn: mat = "Lava_And_Pavement_2"; labelColor = new Color(1f, 0.45f, 0.3f); break;
            default: mat = "Ancient_Cobblestone_5"; break;
        }
        Material m = AssetDatabase.LoadAssetAtPath<Material>(Tex + mat + "/" + mat + ".mat");
        MeshRenderer r = bt.GetComponentInChildren<MeshRenderer>();
        if (r != null && m != null) r.sharedMaterial = m;

        // Uzraksts virs laukuma
        Transform old = bt.transform.Find("Label");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        if (string.IsNullOrEmpty(bt.Label)) return;

        GameObject label = new GameObject("Label");
        label.transform.SetParent(bt.transform, false);
        // Uzraksts laukuma ārpusē (prom no galda centra), lai neaizsedz tēlus
        Vector3 outward = bt.transform.position;
        outward.y = 0f;
        outward = Mathf.Abs(outward.x) > Mathf.Abs(outward.z) ? new Vector3(Mathf.Sign(outward.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(outward.z));
        label.transform.position = bt.transform.position + outward * 1.0f + Vector3.up * (bt.standHeight + 0.05f);
        Camera cam = Camera.main;
        label.transform.rotation = cam != null ? cam.transform.rotation : Quaternion.Euler(50f, 0f, 0f);

        TextMeshPro tmp = label.AddComponent<TextMeshPro>();
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Cooper Black Regular SDF.asset");
        Material outline = AssetDatabase.LoadAssetAtPath<Material>("Assets/Fonts/PauseText Outline.mat");
        if (font != null) tmp.font = font;
        if (outline != null) tmp.fontSharedMaterial = outline;
        tmp.text = bt.Label;
        tmp.fontSize = bt.type == TileType.Start || bt.type == TileType.Finish ? 4.5f : 5.5f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = labelColor;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.rectTransform.sizeDelta = new Vector2(3f, 1f);
    }

    // =====================================================================
    //  APKĀRTNE: ūdens + apaļa cirka arēna kauliņam
    // =====================================================================
    const string MatFolder = "Assets/Materials";

    static void SetupEnvironment()
    {
        if (!AssetDatabase.IsValidFolder(MatFolder)) AssetDatabase.CreateFolder("Assets", "Materials");

        // Zeme -> ūdens
        GameObject ground = GameObject.Find("Ground");
        if (ground != null)
        {
            Material water = GetOrCreate(MatFolder + "/Circus Water.mat", () =>
            {
                Material src = AssetDatabase.LoadAssetAtPath<Material>(Tex + "Water_6/Water_6.mat");
                Material m = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.mainTextureScale = new Vector2(24f, 24f);
                return m;
            });
            Undo.RecordObject(ground.transform, "Apkārtne");
            ground.transform.localScale = new Vector3(80f, 1f, 80f);
            MeshRenderer gr = ground.GetComponent<MeshRenderer>();
            Undo.RecordObject(gr, "Apkārtne");
            gr.sharedMaterial = water;
        }

        // Kauliņa galds: paliek (pēc tā nosaka metienu), bet neredzams; tas sedz visu arēnu
        GameObject board = GameObject.Find("Board");
        float topY = 0.7f;
        if (board != null)
        {
            Undo.RecordObject(board.transform, "Apkārtne");
            board.transform.localScale = new Vector3(11f, 1f, 11f);
            topY = board.transform.position.y + board.transform.localScale.y * 0.5f;
            MeshRenderer br = board.GetComponent<MeshRenderer>();
            if (br != null) { Undo.RecordObject(br, "Apkārtne"); br.enabled = false; }
        }

        // Apaļa arēna ar sarkanbaltām svītrām un zelta malu
        GameObject oldArena = GameObject.Find("CircusArena");
        if (oldArena != null) Undo.DestroyObjectImmediate(oldArena);
        GameObject arena = new GameObject("CircusArena");
        Undo.RegisterCreatedObjectUndo(arena, "Apkārtne");

        Material stripes = GetOrCreate(MatFolder + "/Circus Stripes.mat", () =>
        {
            Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.mainTexture = CreateStripesTexture();
            m.SetFloat("_Smoothness", 0.35f);
            return m;
        });
        Material gold = GetOrCreate(MatFolder + "/Circus Gold.mat", () =>
        {
            Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.color = new Color(0.98f, 0.76f, 0.2f);
            m.SetFloat("_Metallic", 0.4f);
            m.SetFloat("_Smoothness", 0.6f);
            return m;
        });

        // Cilindrs: augstums 2 pie scale.y = 1
        MakeCylinder("Rim", arena.transform, 11.6f, 0.26f, topY - 0.02f, gold);
        MakeCylinder("Ring", arena.transform, 11f, 0.3f, topY, stripes);

        // Neredzamas sieniņas arēnas malā, lai kauliņš neizlido ūdenī
        GameObject walls = new GameObject("DiceWalls");
        walls.transform.SetParent(arena.transform, false);
        const int segments = 20;
        const float radius = 5.5f, height = 4f, thickness = 0.4f;
        float width = 2f * Mathf.PI * radius / segments * 1.15f;
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            GameObject w = new GameObject("Wall " + i);
            w.transform.SetParent(walls.transform, false);
            Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            w.transform.position = dir * (radius + thickness / 2f) + Vector3.up * (topY + height / 2f);
            w.transform.rotation = Quaternion.LookRotation(dir);
            w.layer = 2;   // Ignore Raycast – netraucē klikšķim uz kauliņa
            BoxCollider bc = w.AddComponent<BoxCollider>();
            bc.size = new Vector3(width, height, thickness);
        }
        // Arī "griesti", lai kauliņš neizlec pāri sieniņām
        GameObject lid = new GameObject("Lid");
        lid.transform.SetParent(walls.transform, false);
        lid.transform.position = Vector3.up * (topY + height + 0.2f);
        lid.layer = 2;
        BoxCollider lc = lid.AddComponent<BoxCollider>();
        lc.size = new Vector3(radius * 2.2f, 0.4f, radius * 2.2f);
    }

    static void MakeCylinder(string name, Transform parent, float diameter, float height, float top, Material mat)
    {
        GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        c.name = name;
        c.transform.SetParent(parent, false);
        c.transform.localScale = new Vector3(diameter, height / 2f, diameter);
        c.transform.position = new Vector3(0f, top - height / 2f, 0f);
        Object.DestroyImmediate(c.GetComponent<Collider>());   // kauliņš stāv uz Board, ne uz šī
        c.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    static Material GetOrCreate(string path, System.Func<Material> create)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = create();
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // Cirka manēža: sarkanbalti stari no centra + apaļš centrs
    static Texture2D CreateStripesTexture()
    {
        const int size = 512;
        string path = MatFolder + "/Circus Stripes.png";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color red = new Color(0.82f, 0.12f, 0.14f);
        Color cream = new Color(1f, 0.95f, 0.85f);
        Color center = new Color(0.98f, 0.76f, 0.2f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - size / 2f + 0.5f, dy = y - size / 2f + 0.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / (size / 2f);
                float ang = Mathf.Atan2(dy, dx) / (Mathf.PI * 2f) + 0.5f;
                Color col = ((int)(ang * 16f) % 2 == 0) ? red : cream;
                if (r < 0.16f) col = center;
                else if (r < 0.19f) col = red;
                else if (r > 0.93f) col = red;
                tex.SetPixel(x, y, col);
            }
        tex.Apply();
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void SetupCamera()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Undo.RecordObject(cam.transform, "Spēles laukums");
        // Viss aplis redzams zem augšējās lentes
        cam.transform.position = new Vector3(0f, 12.2f, -10.4f);
        cam.transform.rotation = Quaternion.Euler(46.5f, 0f, 0f);
        Undo.RecordObject(cam, "Spēles laukums");
        cam.fieldOfView = 60f;
    }

    // Uzliek BoardGameManager uz ScriptHolder un aizpilda laukus
    static void BoardGameManagerSetup(out BoardGameManager manager)
    {
        manager = null;
        GameObject holder = GameObject.Find("ScriptHolder");
        if (holder == null || holder.GetComponent<PlayerScript>() == null)
        {
            EditorUtility.DisplayDialog("Spēle", "Atver Circus ainu (vajag ScriptHolder ar PlayerScript).", "OK");
            return;
        }

        manager = holder.GetComponent<BoardGameManager>();
        if (manager == null) manager = Undo.AddComponent<BoardGameManager>(holder);
        Undo.RecordObject(manager, "Spēles laukums");

        manager.dice = Object.FindFirstObjectByType<DiceRollScript>();
        foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.isRootCanvas) { manager.canvas = c; break; }
        manager.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Cooper Black Regular SDF.asset");
        manager.textMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Fonts/PauseText Outline.mat");
        manager.sceneChanger = holder.GetComponent<SceneChangerScript>();
        manager.sounds = holder.GetComponent<SoundEffectScript>();
        manager.cursor = holder.GetComponent<CursorScript>();

        Dictionary<string, Sprite> gui = new Dictionary<string, Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(GuiSheet))
            if (o is Sprite sp) gui[sp.name] = sp;
        gui.TryGetValue("GUI_59", out manager.ribbonSprite);
        gui.TryGetValue("GUI_27", out manager.panelSprite);
        gui.TryGetValue("GUI_9", out manager.buttonSprite);
        gui.TryGetValue("GUI_55", out manager.arrowSprite);
        EditorUtility.SetDirty(manager);

        // Visi 7 tēli tādā pašā secībā kā izvēlnē
        PlayerScript ps = holder.GetComponent<PlayerScript>();
        string[] prefabs = { "EvilMan", "FallenAngel1", "FallenAngel2", "Golem", "Orc", "Warrior1", "Warrior2" };
        List<GameObject> list = new List<GameObject>();
        foreach (string p in prefabs)
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + p + "Player.prefab");
            if (go != null) list.Add(go);
        }
        if (list.Count == prefabs.Length)
        {
            Undo.RecordObject(ps, "Spēles laukums");
            ps.playerPrefabs = list.ToArray();
            EditorUtility.SetDirty(ps);
        }
    }
}
