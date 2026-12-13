using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools -> Riču raču -> 3. Uzbūvēt laukumu
// "Saldumu karaliste": Riču raču krusts uz šokolādes kūkas, mājas ar piparkūku mājiņām,
// kūka centrā, saldumu dekorācijas un kauliņa šķīvis blakus laukumam. Atsaukt: Ctrl+Z.
public static class RicuRacuBoardBuilder
{
    const float Cell = 1.3f;        // attālums starp apļiem
    const float Top = 1f;           // laukumu virsmas augstums
    const string MatFolder = "Assets/Materials/RicuRacu";
    const string Sugar = "Assets/Sprites/SugerWorld/Environment/";

    // Kauliņa šķīvis pa labi no laukuma
    static readonly Vector3 DicePlate = new Vector3(11.5f, 0f, -2.5f);
    const float DicePlateRadius = 2.6f;

    static Material choc, cream, biscuit, cherry, gold;
    static Material[] colorMat, lightMat;

    [MenuItem("Tools/Riču raču/3. Uzbūvēt laukumu")]
    public static void Build()
    {
        if (EditorSceneManager.GetActiveScene().name != "RicuRacu")
        {
            EditorUtility.DisplayDialog("Riču raču", "Vispirms atver RicuRacu ainu.", "OK");
            return;
        }

        // Vecais laukums prom (arī ar veco nosaukumu "LudoBoard")
        foreach (string oldName in new[] { "RicuRacuBoard", "LudoBoard" })
        {
            GameObject old = GameObject.Find(oldName);
            while (old != null)
            {
                Undo.DestroyObjectImmediate(old);
                old = GameObject.Find(oldName);
            }
        }

        MakeMaterials();

        GameObject root = new GameObject("RicuRacuBoard");
        Undo.RegisterCreatedObjectUndo(root, "Riču raču laukums");
        RicuRacuBoard board = root.AddComponent<RicuRacuBoard>();

        BuildCake(root.transform);
        BuildTrack(root.transform, board);
        BuildHomeColumns(root.transform, board);
        BuildYards(root.transform, board);
        BuildCenter(root.transform, board);
        BuildDecorations(root.transform);
        BuildSprinkles(root.transform);
        BuildDicePlate(root.transform);
        BuildCottonCandySea(root.transform);
        SetupCamera();

        // Spēles loģikai jauno laukumu piesaista automātiski
        RicuRacuGameManager gm = Object.FindFirstObjectByType<RicuRacuGameManager>();
        if (gm != null) { Undo.RecordObject(gm, "Riču raču laukums"); gm.board = board; EditorUtility.SetDirty(gm); }

        EditorUtility.SetDirty(board);
        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log("Riču raču laukums uzbūvēts. Saglabā ar Ctrl+S.");
    }

    // ---------------- Režģis ----------------
    // Riču raču režģis 11x11, centrs (5,5). Šūna (gx, gz) -> punkts uz laukuma virsmas
    static Vector3 Grid(float gx, float gz) => new Vector3((gx - 5f) * Cell, Top, (gz - 5f) * Cell);

    // 40 laukumu aplis pulksteņrādītāja virzienā (skatoties no augšas).
    // Indekss 0 – rozā starts (kreisajā pusē), 10 – zaļais, 20 – dzeltenais, 30 – zilais.
    static List<Vector2Int> TrackCells()
    {
        List<Vector2Int> c = new List<Vector2Int>();
        for (int x = 0; x <= 4; x++) c.Add(new Vector2Int(x, 6));      // kreisā roka →
        for (int z = 7; z <= 10; z++) c.Add(new Vector2Int(4, z));     // uz augšu
        c.Add(new Vector2Int(5, 10));
        for (int z = 10; z >= 6; z--) c.Add(new Vector2Int(6, z));     // uz leju
        for (int x = 7; x <= 10; x++) c.Add(new Vector2Int(x, 6));     // labā roka →
        c.Add(new Vector2Int(10, 5));
        for (int x = 10; x >= 6; x--) c.Add(new Vector2Int(x, 4));     // ←
        for (int z = 3; z >= 0; z--) c.Add(new Vector2Int(6, z));      // uz leju
        c.Add(new Vector2Int(5, 0));
        for (int z = 0; z <= 4; z++) c.Add(new Vector2Int(4, z));      // uz augšu
        for (int x = 3; x >= 0; x--) c.Add(new Vector2Int(x, 4));      // kreisā roka ←
        c.Add(new Vector2Int(0, 5));
        return c;   // 40
    }

    // Finiša laukumi (no ārpuses uz centru): kreisais, augšējais, labais, apakšējais
    static Vector2Int HomeCell(int player, int i)
    {
        switch (player)
        {
            case 0: return new Vector2Int(1 + i, 5);
            case 1: return new Vector2Int(5, 9 - i);
            case 2: return new Vector2Int(9 - i, 5);
            default: return new Vector2Int(5, 1 + i);
        }
    }

    // Māju (4 apļi) centri stūros
    static Vector2 YardGrid(int player)
    {
        switch (player)
        {
            case 0: return new Vector2(0.5f, 9.5f);
            case 1: return new Vector2(9.5f, 9.5f);
            case 2: return new Vector2(9.5f, 0.5f);
            default: return new Vector2(0.5f, 0.5f);
        }
    }

    // ---------------- Daļas ----------------
    static void BuildCake(Transform root)
    {
        // Šokolādes pamatne + glazūra + pilieni gar malām
        Box("CakeBase", root, new Vector3(0f, 0.3f, 0f), new Vector3(15.6f, 1.0f, 15.6f), choc);
        Box("Icing", root, new Vector3(0f, 0.85f, 0f), new Vector3(15.8f, 0.12f, 15.8f), cream);
        Transform drips = Empty("Drips", root);
        for (int side = 0; side < 4; side++)
            for (int i = 0; i < 8; i++)
            {
                float a = -7.4f + i * 2.1f + (side % 2) * 0.9f;
                Vector3 p = side == 0 ? new Vector3(a, 0.62f, -7.85f)
                          : side == 1 ? new Vector3(7.85f, 0.62f, a)
                          : side == 2 ? new Vector3(-a, 0.62f, 7.85f)
                          : new Vector3(-7.85f, 0.62f, -a);
                float len = 0.35f + ((i * 7 + side * 3) % 5) * 0.08f;
                GameObject d = Prim(PrimitiveType.Capsule, "Drip", drips, p, new Vector3(0.45f, len, 0.45f), cream);
                d.transform.position -= Vector3.up * (len * 0.5f);
            }
    }

    static void BuildTrack(Transform root, RicuRacuBoard board)
    {
        Transform parent = Empty("Track", root);
        List<Vector2Int> cells = TrackCells();

        // Lakricas "taciņa", kas savieno apļus
        Transform path = Empty("Path", parent);
        for (int i = 0; i < cells.Count; i++)
        {
            Vector3 a = Grid(cells[i].x, cells[i].y);
            Vector3 b = Grid(cells[(i + 1) % cells.Count].x, cells[(i + 1) % cells.Count].y);
            GameObject link = Prim(PrimitiveType.Cube, "Link " + i, path, (a + b) * 0.5f + Vector3.down * 0.08f,
                                   new Vector3(0.22f, 0.06f, Vector3.Distance(a, b)), choc);
            link.transform.rotation = Quaternion.LookRotation(b - a);
        }

        for (int i = 0; i < cells.Count; i++)
        {
            int startOf = -1;
            for (int p = 0; p < 4; p++) if (RicuRacuBoard.StartIndex(p) == i) startOf = p;
            Transform cell = Dot(parent, "Track " + i.ToString("00"), Grid(cells[i].x, cells[i].y),
                                 startOf >= 0 ? colorMat[startOf] : biscuit, startOf >= 0 ? cream : choc);
            board.track[i] = cell;
        }
        BuildSpecialTiles(board, cells);
    }

    // Īpašie laukumi: katrā krusta ceturtdaļā viens paātrinošs un viens kavējošs.
    // Nav uz starta laukumiem (0, 10, 20, 30).
    static void BuildSpecialTiles(RicuRacuBoard board, List<Vector2Int> cells)
    {
        board.trackTypes = new RicuRacuTileType[RicuRacuBoard.TrackLength];
        var specials = new Dictionary<int, RicuRacuTileType>
        {
            { 3, RicuRacuTileType.Rocket },     { 7, RicuRacuTileType.ChocolateSlide },
            { 13, RicuRacuTileType.SugarWind }, { 17, RicuRacuTileType.Caramel },
            { 23, RicuRacuTileType.Rocket },    { 27, RicuRacuTileType.ChocolateSlide },
            { 33, RicuRacuTileType.SugarWind }, { 37, RicuRacuTileType.Caramel },
        };

        Material rocket = Mat("Rocket Orange", new Color(1f, 0.55f, 0.15f), 0.6f);
        Material wind = Mat("Sugar Wind", new Color(0.55f, 0.85f, 1f), 0.6f);
        Material caramel = Mat("Caramel", new Color(0.85f, 0.55f, 0.2f), 0.95f);
        Material darkChoc = Mat("Dark Chocolate", new Color(0.25f, 0.13f, 0.07f), 0.7f);

        foreach (var kv in specials)
        {
            int i = kv.Key;
            board.trackTypes[i] = kv.Value;
            Transform cell = board.track[i];
            Vector3 top = cell.position;
            Vector2Int nextCell = cells[(i + 1) % cells.Count];
            Vector3 forward = Grid(nextCell.x, nextCell.y) - top;
            forward.y = 0f;
            MeshRenderer face = cell.Find("Face").GetComponent<MeshRenderer>();

            switch (kv.Value)
            {
                case RicuRacuTileType.Rocket:          // divas bultas uz priekšu
                    face.sharedMaterial = rocket;
                    Chevron(cell, top, forward, 0.12f, cream);
                    Chevron(cell, top, forward, -0.12f, cream);
                    break;
                case RicuRacuTileType.ChocolateSlide:  // divas bultas atpakaļ
                    face.sharedMaterial = darkChoc;
                    Chevron(cell, top, -forward, 0.12f, cream);
                    Chevron(cell, top, -forward, -0.12f, cream);
                    break;
                case RicuRacuTileType.SugarWind:       // mazs cukura kauliņš
                    face.sharedMaterial = wind;
                    GameObject cube = Prim(PrimitiveType.Cube, "SugarCube", cell, top + Vector3.up * 0.15f, Vector3.one * 0.26f, cream);
                    cube.transform.rotation = Quaternion.Euler(0f, 30f, 0f);
                    break;
                case RicuRacuTileType.Caramel:         // lipīga karameļu peļķe
                    face.sharedMaterial = caramel;
                    Prim(PrimitiveType.Sphere, "Puddle", cell, top + Vector3.up * 0.04f, new Vector3(0.62f, 0.06f, 0.5f), caramel);
                    break;
            }
        }
    }

    // Bulta ">" no diviem plāniem kubiņiem, vērsta virzienā dir
    static void Chevron(Transform parent, Vector3 top, Vector3 dir, float offset, Material m)
    {
        Transform c = Empty("Arrow", parent);
        c.position = top + Vector3.up * 0.05f;
        c.rotation = Quaternion.LookRotation(dir.normalized);
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject arm = Prim(PrimitiveType.Cube, "Arm", c, c.position, new Vector3(0.07f, 0.04f, 0.3f), m);
            arm.transform.localPosition = new Vector3(0.1f * side, 0f, 0.05f + offset);
            arm.transform.localRotation = Quaternion.Euler(0f, -45f * side, 0f);
        }
    }

    static void BuildHomeColumns(Transform root, RicuRacuBoard board)
    {
        Transform parent = Empty("HomeColumns", root);
        for (int p = 0; p < 4; p++)
            for (int i = 0; i < RicuRacuBoard.HomeLength; i++)
            {
                Vector2Int c = HomeCell(p, i);
                board.homeColumns[p * RicuRacuBoard.HomeLength + i] =
                    Dot(parent, "Home P" + p + " " + i, Grid(c.x, c.y), lightMat[p], colorMat[p]);
            }
    }

    static void BuildYards(Transform root, RicuRacuBoard board)
    {
        Transform parent = Empty("Yards", root);
        for (int p = 0; p < 4; p++)
        {
            Vector2 g = YardGrid(p);
            Vector3 c = Grid(g.x, g.y);
            Transform yard = Empty("Yard P" + p, parent);
            yard.position = c;
            // Apaļš krāsains "cepums" zem mājas apļiem
            Prim(PrimitiveType.Cylinder, "Base", yard, c + Vector3.down * 0.08f,
                 new Vector3(Cell * 2.6f, 0.06f, Cell * 2.6f), colorMat[p]);

            for (int i = 0; i < 4; i++)
            {
                float ox = i % 2 == 0 ? -0.5f : 0.5f;
                float oz = i < 2 ? 0.5f : -0.5f;
                board.yardSlots[p * 4 + i] = Dot(yard, "Slot " + i, Grid(g.x + ox, g.y + oz), cream, lightMat[p]);
            }
        }
    }

    static void BuildCenter(Transform root, RicuRacuBoard board)
    {
        Transform parent = Empty("Center", root);
        Vector3 c = Grid(5, 5);
        // Maza trīsstāvu kūka ar ķirsi pašā vidū
        Prim(PrimitiveType.Cylinder, "Tier1", parent, c + Vector3.up * 0.12f, new Vector3(1.15f, 0.12f, 1.15f), choc);
        Prim(PrimitiveType.Cylinder, "Tier2", parent, c + Vector3.up * 0.36f, new Vector3(0.85f, 0.12f, 0.85f), lightMat[0]);
        Prim(PrimitiveType.Cylinder, "Tier3", parent, c + Vector3.up * 0.58f, new Vector3(0.55f, 0.1f, 0.55f), cream);
        Prim(PrimitiveType.Sphere, "Cherry", parent, c + Vector3.up * 0.82f, Vector3.one * 0.3f, cherry);
        Transform point = Empty("CenterPoint", parent);
        point.position = c;
        board.center = point;
    }

    static void BuildDecorations(Transform root)
    {
        Transform parent = Empty("Decorations", root);
        Sprite house = AssetDatabase.LoadAssetAtPath<Sprite>(Sugar + "HouseGingerbread.png");
        string[] trees = { "TreeIceCream99", "TreeMintChocChip", "TreeIceCreams", "TreeIceCream99" };

        // Brīvie stūri starp krusta rokām. Apakšējos stūros liekam tuvāk malai,
        // lai bildes neaizsedz ceļu aiz tām.
        Vector2[] houseSpots = { new Vector2(2.7f, 7.1f), new Vector2(7.3f, 7.1f), new Vector2(7.3f, 1.5f), new Vector2(2.7f, 1.5f) };
        Vector2[] treeSpots = { new Vector2(0.7f, 7.3f), new Vector2(9.3f, 7.3f), new Vector2(8.7f, 2.1f), new Vector2(0.6f, 2.3f) };
        for (int p = 0; p < 4; p++)
        {
            if (house != null)
                Decoration("House P" + p, parent, house, Grid(houseSpots[p].x, houseSpots[p].y), 2.1f);
            Sprite t = AssetDatabase.LoadAssetAtPath<Sprite>(Sugar + trees[p] + ".png");
            if (t != null)
                Decoration("Tree P" + p, parent, t, Grid(treeSpots[p].x, treeSpots[p].y), 2.0f);
        }

        // Peldoši saldumi debesīs ap kūku
        string[] floaters = { "DonutPink", "CakeSliceTall", "DonutYellow", "CreamCherry", "CakeMacaron", "CakeChocBall" };
        Vector3[] spots =
        {
            new Vector3(-12f, 2.5f, 6f), new Vector3(-11f, -1f, -6f), new Vector3(-3f, 4f, 13f),
            new Vector3(6f, 3f, 12f), new Vector3(13f, 2f, 7f), new Vector3(16f, -1f, -9f),
        };
        for (int i = 0; i < floaters.Length; i++)
        {
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(Sugar + floaters[i] + ".png");
            if (s == null) continue;
            GameObject d = Decoration("Floating " + floaters[i], parent, s, spots[i], 2.2f);
            Floating f = d.AddComponent<Floating>();
            f.spinSpeed = 0f;
            f.bobHeight = 0.4f;
            f.bobSpeed = 0.25f + i * 0.04f;
        }
    }

    // Krāsainas kaisāmās konfektes uz glazūras (tikai brīvajās vietās)
    static void BuildSprinkles(Transform root)
    {
        Transform parent = Empty("Sprinkles", root);
        List<Vector3> busy = new List<Vector3>();
        foreach (Vector2Int c in TrackCells()) busy.Add(Grid(c.x, c.y));
        for (int p = 0; p < 4; p++)
        {
            for (int i = 0; i < 4; i++) { Vector2Int h = HomeCell(p, i); busy.Add(Grid(h.x, h.y)); }
            Vector2 y = YardGrid(p);
            busy.Add(Grid(y.x, y.y));
        }
        busy.Add(Grid(5, 5));

        Material[] mats = { colorMat[0], colorMat[1], colorMat[2], colorMat[3], cherry, cream };
        Random.State old = Random.state;
        Random.InitState(1234);   // vienmēr vienāds raksts
        int made = 0;
        for (int tries = 0; tries < 2000 && made < 140; tries++)
        {
            Vector3 pos = new Vector3(Random.Range(-7.4f, 7.4f), Top - 0.06f, Random.Range(-7.4f, 7.4f));
            bool free = true;
            foreach (Vector3 b in busy)
            {
                float d = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(b.x, b.z));
                if (d < 0.85f || (d < 2.4f && IsYard(b, busy))) { free = false; break; }
            }
            if (!free) continue;
            GameObject sp = Prim(PrimitiveType.Capsule, "Sprinkle", parent, pos, new Vector3(0.09f, 0.16f, 0.09f), mats[made % mats.Length]);
            sp.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            made++;
        }
        Random.state = old;
    }

    static bool IsYard(Vector3 point, List<Vector3> busy)
    {
        for (int p = 0; p < 4; p++)
        {
            Vector2 y = YardGrid(p);
            if ((Grid(y.x, y.y) - point).sqrMagnitude < 0.01f) return true;
        }
        return false;
    }

    static void BuildDicePlate(Transform root)
    {
        Transform parent = Empty("DicePlate", root);
        Vector3 c = DicePlate;

        // Neredzamais kauliņa galds (pēc tā nosaka metienu) – esošais Board
        GameObject boardGo = GameObject.Find("Board");
        float plateTop = 0.7f;
        if (boardGo != null)
        {
            Undo.RecordObject(boardGo.transform, "Riču raču laukums");
            boardGo.transform.position = new Vector3(c.x, 0.2f, c.z);
            boardGo.transform.localScale = new Vector3(DicePlateRadius * 2f, 1f, DicePlateRadius * 2f);
            plateTop = boardGo.transform.position.y + 0.5f;
            MeshRenderer br = boardGo.GetComponent<MeshRenderer>();
            if (br != null) { Undo.RecordObject(br, "Riču raču laukums"); br.enabled = false; }
        }

        // Redzamais šķīvis: zelta mala + rozā glazūra
        GameObject rim = Prim(PrimitiveType.Cylinder, "Rim", parent, new Vector3(c.x, plateTop - 0.18f, c.z),
                              new Vector3(DicePlateRadius * 2.2f, 0.16f, DicePlateRadius * 2.2f), gold);
        Prim(PrimitiveType.Cylinder, "Plate", parent, new Vector3(c.x, plateTop - 0.08f, c.z),
             new Vector3(DicePlateRadius * 2f, 0.08f, DicePlateRadius * 2f), cream);
        rim.transform.SetAsFirstSibling();

        // Neredzamas sieniņas un griesti (Ignore Raycast, lai var klikšķināt kauliņu)
        Transform walls = Empty("DiceWalls", parent);
        const int seg = 16; const float h = 4f, t = 0.4f;
        float w = 2f * Mathf.PI * DicePlateRadius / seg * 1.2f;
        for (int i = 0; i < seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            GameObject wall = new GameObject("Wall " + i);
            wall.layer = 2;
            wall.transform.SetParent(walls, false);
            wall.transform.position = c + dir * (DicePlateRadius + t / 2f) + Vector3.up * (plateTop + h / 2f);
            wall.transform.rotation = Quaternion.LookRotation(dir);
            wall.AddComponent<BoxCollider>().size = new Vector3(w, h, t);
        }
        GameObject lid = new GameObject("Lid");
        lid.layer = 2;
        lid.transform.SetParent(walls, false);
        lid.transform.position = c + Vector3.up * (plateTop + h + 0.2f);
        lid.AddComponent<BoxCollider>().size = new Vector3(DicePlateRadius * 2.4f, 0.4f, DicePlateRadius * 2.4f);

        // Kauliņš virs šķīvja (tā sākuma vieta)
        DiceRollScript dice = Object.FindFirstObjectByType<DiceRollScript>();
        if (dice != null)
        {
            Undo.RecordObject(dice.transform, "Riču raču laukums");
            dice.transform.position = new Vector3(c.x, plateTop + 1.3f, c.z);
        }
    }

    // Rozā "cukurvates jūra" zem kūkas un mākoņi ap to
    static void BuildCottonCandySea(Transform root)
    {
        Transform parent = Empty("CottonCandySea", root);
        Material sea = Mat("Cotton Candy Sea", new Color(0.9f, 0.72f, 0.95f), 0.75f);
        Prim(PrimitiveType.Plane, "Sea", parent, new Vector3(2f, -4f, 0f), new Vector3(30f, 1f, 30f), sea);

        Object[] all = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Cartoon_Clouds_Set_Transparent_PNG_Clip_Art_Image.png");
        List<Sprite> clouds = new List<Sprite>();
        foreach (Object o in all) if (o is Sprite sp) clouds.Add(sp);
        if (clouds.Count == 0) return;

        Vector3[] spots =
        {
            new Vector3(-13f, -2.5f, -9f), new Vector3(-15f, -1.5f, 3f), new Vector3(-8f, -2.5f, 13f),
            new Vector3(5f, -2f, 15f), new Vector3(17f, -2f, 9f), new Vector3(19f, -2.5f, -4f),
            new Vector3(8f, -3f, -12f), new Vector3(-3f, -3f, -12f),
        };
        Color[] tints = { new Color(1f, 0.85f, 0.95f), new Color(0.85f, 0.9f, 1f), Color.white };
        for (int i = 0; i < spots.Length; i++)
        {
            GameObject cl = Decoration("Cloud " + i, parent, clouds[i % clouds.Count], spots[i], 3.5f + (i % 3));
            cl.GetComponentInChildren<SpriteRenderer>().color = tints[i % tints.Length];
            Floating f = cl.AddComponent<Floating>();
            f.spinSpeed = 0f;
            f.bobHeight = 0.25f;
            f.bobSpeed = 0.12f + i * 0.02f;
        }
    }

    static void SetupCamera()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Undo.RecordObject(cam.transform, "Riču raču laukums");
        cam.transform.position = new Vector3(2.8f, 16.5f, -8.6f);
        cam.transform.rotation = Quaternion.Euler(62f, 0f, 0f);
        Undo.RecordObject(cam, "Riču raču laukums");
        cam.fieldOfView = 55f;
    }

    // ---------------- Palīgfunkcijas ----------------
    // Apaļš laukums (konfekte) ar maliņu. Atgriež punktu uz virsmas, kur stāv figūra.
    static Transform Dot(Transform parent, string name, Vector3 top, Material face, Material rim)
    {
        Transform cell = Empty(name, parent);
        cell.position = top;
        Prim(PrimitiveType.Cylinder, "Rim", cell, top + Vector3.down * 0.07f, new Vector3(1.02f, 0.06f, 1.02f), rim);
        Prim(PrimitiveType.Cylinder, "Face", cell, top + Vector3.down * 0.03f, new Vector3(0.84f, 0.05f, 0.84f), face);
        return cell;
    }

    // 2D bilde, kas stāv uz zemes un skatās uz kameru. Objekta punkts ir pie "kājām".
    static GameObject Decoration(string name, Transform parent, Sprite sprite, Vector3 feet, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = feet;
        GameObject pic = new GameObject("Sprite");
        pic.transform.SetParent(go.transform, false);
        SpriteRenderer sr = pic.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        float scale = height / Mathf.Max(0.01f, sprite.bounds.size.y);
        pic.transform.localScale = Vector3.one * scale;
        pic.transform.localPosition = Vector3.up * (height * 0.5f - sprite.bounds.center.y * scale);
        go.AddComponent<Billboard>();
        return go;
    }

    static Transform Empty(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material m)
        => Prim(PrimitiveType.Cube, name, parent, pos, size, m);

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = scale;
        Object.DestroyImmediate(g.GetComponent<Collider>());   // laukums nedrīkst traucēt kauliņam
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    static void MakeMaterials()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(MatFolder)) AssetDatabase.CreateFolder("Assets/Materials", "RicuRacu");

        choc = Mat("Chocolate", new Color(0.36f, 0.2f, 0.12f), 0.55f);
        cream = Mat("Cream", new Color(1f, 0.96f, 0.88f), 0.4f);
        biscuit = Mat("Biscuit", new Color(0.93f, 0.78f, 0.55f), 0.25f);
        cherry = Mat("Cherry", new Color(0.85f, 0.05f, 0.12f), 0.85f);
        gold = Mat("Gold", new Color(0.98f, 0.76f, 0.2f), 0.6f);

        RicuRacuBoard tmp = new GameObject("tmp").AddComponent<RicuRacuBoard>();
        Color[] cols = tmp.playerColors;
        Object.DestroyImmediate(tmp.gameObject);
        string[] names = { "Strawberry", "Mint", "Lemon", "Blueberry" };
        colorMat = new Material[4];
        lightMat = new Material[4];
        for (int i = 0; i < 4; i++)
        {
            colorMat[i] = Mat(names[i], cols[i], 0.5f);
            lightMat[i] = Mat(names[i] + " Light", Color.Lerp(cols[i], Color.white, 0.45f), 0.4f);
        }
    }

    static Material Mat(string name, Color color, float smooth)
    {
        string path = MatFolder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = color;
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }
}
