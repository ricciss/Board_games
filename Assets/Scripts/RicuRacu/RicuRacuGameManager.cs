using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Don't Get Angry (Riču raču) spēles loģika:
// 2–4 spēlētāji, katram 4 figūras. Jāuzmet 6, lai izietu no mājām; ar 6 met vēlreiz.
// Uzkāpjot uz pretinieka figūras, tā tiek izsista atpakaļ mājās.
// Uzvar tas, kurš pirmais visas 4 figūras ieved finišā.
public class RicuRacuGameManager : MonoBehaviour
{
    public static RicuRacuGameManager Instance { get; private set; }

    [Header("Laukums un kauliņš")]
    public RicuRacuBoard board;
    public DiceRollScript dice;

    [Header("Tēli (tie paši, kas cirkā)")]
    public GameObject[] playerPrefabs;
    [Tooltip("Figūras augstums uz laukuma")]
    public float pieceHeight = 1.8f;
    [Tooltip("Gredzenu krāsas pēc vietas: rozā, zaļš, dzeltens, zils")]
    public Material[] seatMaterials = new Material[4];
    public Material highlightMaterial;

    [Header("Spēle")]
    public float computerThinkTime = 0.8f;
    public float diceTimeout = 8f;
    public float stepTime = 0.3f;        // viens solis ejot
    public float runBackStepTime = 0.08f; // izsistā figūra skrien atpakaļ

    [Header("Izskats (UI)")]
    public Canvas canvas;
    public TMP_FontAsset font;
    public Material textMaterial;
    public Sprite ribbonSprite;
    public Sprite panelSprite;
    public Sprite buttonSprite;
    public Sprite circleSprite;

    [Header("Citi")]
    public SceneChangerScript sceneChanger;
    public SoundEffectScript sounds;
    public CursorScript cursor;

    // ---------- Spēlētāji ----------
    public class Player
    {
        public string name;
        public bool human;
        public int characterIndex;
        public int seat;
        public Color color;
        public List<RicuRacuPiece> pieces = new List<RicuRacuPiece>();
        public int captures;     // cik pretiniekus izsita
        public int timesCaptured; // cik reizes izsita viņu
        public int badTiles;      // cik reizes uzkāpa uz kavējoša laukuma
        public bool skipNextTurn; // iesprūda karamelē
        public TMP_Text listText;
        public int Finished => pieces.FindAll(x => x.InFinish).Count;
    }

    struct Move
    {
        public RicuRacuPiece piece;
        public int target;              // jaunais solis
        public RicuRacuPiece victim;    // pretinieks, ko izsitīs (vai null)
    }

    readonly List<Player> players = new List<Player>();
    readonly List<RicuRacuPiece> allPieces = new List<RicuRacuPiece>();
    bool gameOver;
    float gameStartTime;

    // Cilvēka izvēle
    List<Move> choosing;
    RicuRacuPiece chosen, hoverPiece;
    GameObject targetMarker;

    // UI
    TMP_Text turnText, hintText, messageText;
    Coroutine messageRoutine;

    void Awake()
    {
        Instance = this;
    }

    IEnumerator Start()
    {
        if (board == null) board = FindFirstObjectByType<RicuRacuBoard>();
        if (dice == null) dice = FindFirstObjectByType<DiceRollScript>();
        if (board == null || dice == null || playerPrefabs == null || playerPrefabs.Length == 0)
        {
            Debug.LogError("RicuRacuGameManager: nav laukuma, kauliņa vai tēlu. Palaid Tools -> Riču raču -> 4.");
            yield break;
        }
        dice.clickEnabled = false;

        CreatePlayers();
        BuildUI();
        SetupRerollButton();
        CreateTargetMarker();

        yield return null;
        ShowMessage("Don't get angry!", 1.3f);
        yield return new WaitForSeconds(1.5f);
        yield return GameLoop();
    }

    // =====================================================================
    //  SPĒLĒTĀJI UN FIGŪRAS
    // =====================================================================
    void CreatePlayers()
    {
        int count = Mathf.Clamp(PlayerPrefs.GetInt("PlayerCount", 2), 2, 4);
        // 2 spēlētāji sēž pretī viens otram, kā īstajā spēlē
        int[] seats = count == 2 ? new[] { 0, 2 } : count == 3 ? new[] { 0, 1, 2 } : new[] { 0, 1, 2, 3 };

        int mainChar = Mathf.Clamp(PlayerPrefs.GetInt("SelectedCharacter", 0), 0, playerPrefabs.Length - 1);
        string mainName = PlayerPrefs.GetString("PlayerName", "Player");
        if (string.IsNullOrWhiteSpace(mainName)) mainName = "Player";

        // Datora spēlētājiem – citi tēli un vārdi (neatkārtojas)
        List<int> freeChars = new List<int>();
        for (int c = 0; c < playerPrefabs.Length; c++) if (c != mainChar) freeChars.Add(c);
        Shuffle(freeChars);
        List<string> freeNames = new List<string>();
        TextAsset names = Resources.Load<TextAsset>("playernames");
        if (names != null)
            foreach (string n in names.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string t = n.Trim();
                if (t.Length > 0 && !freeNames.Contains(t) && !string.Equals(t, mainName.Trim(), StringComparison.OrdinalIgnoreCase))
                    freeNames.Add(t);
            }
        Shuffle(freeNames);

        for (int i = 0; i < count; i++)
        {
            Player p = new Player
            {
                human = i == 0,
                seat = seats[i],
                characterIndex = i == 0 ? mainChar : freeChars[(i - 1) % Mathf.Max(1, freeChars.Count)],
                name = i == 0 ? mainName : (i - 1 < freeNames.Count ? freeNames[i - 1] : "Player " + (i + 1)),
            };
            p.color = board.playerColors[p.seat];
            for (int k = 0; k < RicuRacuBoard.PiecesPerPlayer; k++) p.pieces.Add(CreatePiece(p, k));
            players.Add(p);
        }
    }

    RicuRacuPiece CreatePiece(Player owner, int k)
    {
        Vector3 slot = board.YardPoint(owner.seat, k);
        GameObject go = Instantiate(playerPrefabs[owner.characterIndex], slot, Quaternion.identity);
        go.name = owner.name + " piece " + (k + 1);

        // Vārds virs galvas nav vajadzīgs (16 figūras) – vārdi ir sarakstā ekrānā
        Transform nameField = go.transform.Find("NameField");
        if (nameField != null) nameField.gameObject.SetActive(false);

        PlayerPiece body = go.GetComponent<PlayerPiece>();
        if (body == null) body = go.AddComponent<PlayerPiece>();
        body.playerName = owner.name;
        body.isHuman = owner.human;
        body.characterIndex = owner.characterIndex;
        body.SetHeight(pieceHeight);
        body.walkStepTime = stepTime;
        body.runStepTime = runBackStepTime;
        body.stepBob = 0.05f;
        go.transform.position = slot + Vector3.up * body.FeetOffset;

        // Klikšķim: kolaiders pēc bildes izmēra
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        BoxCollider col = go.AddComponent<BoxCollider>();
        if (sr != null && sr.sprite != null)
        {
            col.center = sr.sprite.bounds.center;
            col.size = new Vector3(sr.sprite.bounds.size.x * 0.7f, sr.sprite.bounds.size.y, 0.3f);
        }

        RicuRacuPiece piece = go.AddComponent<RicuRacuPiece>();
        piece.seat = owner.seat;
        piece.index = k;
        piece.step = -1;
        piece.body = body;

        // Krāsains gredzens zem kājām
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = go.name + " ring";
        Destroy(ring.GetComponent<Collider>());
        Material m = owner.seat < seatMaterials.Length ? seatMaterials[owner.seat] : null;
        if (m != null) ring.GetComponent<MeshRenderer>().sharedMaterial = m;
        piece.ring = ring.transform;

        body.PlayIdle();
        allPieces.Add(piece);
        return piece;
    }

    Player Owner(RicuRacuPiece piece) => players.Find(p => p.seat == piece.seat);

    Vector3 StandPoint(RicuRacuPiece piece, int step)
    {
        Vector3 basePoint = step < 0 ? board.YardPoint(piece.seat, piece.index) : board.PathPoint(piece.seat, step);
        return basePoint + Vector3.up * piece.body.FeetOffset;
    }

    // =====================================================================
    //  NOTEIKUMI
    // =====================================================================
    // Kura figūra stāv uz apļa laukuma (vai null)
    RicuRacuPiece PieceOnTrack(int trackIndex)
    {
        foreach (RicuRacuPiece x in allPieces)
            if (x.OnTrack && RicuRacuBoard.TrackIndex(x.seat, x.step) == trackIndex) return x;
        return null;
    }

    List<Move> LegalMoves(Player p, int roll)
    {
        List<Move> moves = new List<Move>();
        foreach (RicuRacuPiece pc in p.pieces)
        {
            int target;
            if (pc.InYard)
            {
                if (roll != 6) continue;
                target = 0;
            }
            else
            {
                target = pc.step + roll;
                if (target > RicuRacuBoard.FinishStep) continue;   // finišā jāiekļūst precīzi
            }

            RicuRacuPiece victim = null;
            if (target <= RicuRacuBoard.LastTrackStep)
            {
                RicuRacuPiece there = PieceOnTrack(RicuRacuBoard.TrackIndex(p.seat, target));
                if (there != null)
                {
                    if (there.seat == p.seat) continue;   // uz savas figūras nevar
                    victim = there;
                }
            }
            else
            {
                // Finišā nevar pārlēkt pāri savām figūrām un nevar nostāties uz tām
                bool blocked = false;
                foreach (RicuRacuPiece other in p.pieces)
                    if (other != pc && other.InFinish && other.step > pc.step && other.step <= target) blocked = true;
                if (blocked) continue;
            }
            moves.Add(new Move { piece = pc, target = target, victim = victim });
        }
        return moves;
    }

    // =====================================================================
    //  GĀJIENI
    // =====================================================================
    IEnumerator GameLoop()
    {
        gameStartTime = Time.time;
        int turn = 0;
        while (!gameOver)
        {
            Player p = players[turn % players.Count];
            UpdatePlayerList(p);

            // Karamele: šis gājiens tiek izlaists
            if (p.skipNextTurn)
            {
                p.skipNextTurn = false;
                SetTurnText(p, "is stuck in caramel!");
                ShowMessage(p.name + " skips a turn!", 1.2f);
                yield return new WaitForSeconds(1.6f);
                turn++;
                continue;
            }

            bool again = true;
            while (again && !gameOver)
            {
                again = false;
                // Ja uz laukuma nav nevienas figūras – 3 mēģinājumi uzmest 6
                bool nothingOut = !p.pieces.Exists(x => x.OnTrack);
                int tries = nothingOut ? 3 : 1;

                for (int attempt = 1; attempt <= tries && !gameOver; attempt++)
                {
                    int roll = 0;
                    string tryText = tries > 1 ? "  (try " + attempt + "/3)" : "";
                    yield return RollDice(p, tryText, r => roll = r);
                    ShowMessage(p.name + " rolled " + roll + "!", 0.9f);
                    yield return new WaitForSeconds(0.5f);

                    List<Move> moves = LegalMoves(p, roll);
                    if (moves.Count == 0)
                    {
                        if (attempt < tries) continue;
                        SetTurnText(p, "No moves this time");
                        yield return new WaitForSeconds(1.0f);
                        break;
                    }

                    Move move = new Move();
                    if (HumanPlays(p)) yield return HumanChoose(p, moves, m => move = m);
                    else
                    {
                        SetTurnText(p, "is thinking...");
                        yield return new WaitForSeconds(computerThinkTime * 0.6f);
                        move = ComputerChoose(moves);
                    }

                    yield return DoMove(p, move);
                    bool bonus = false;
                    yield return ApplyTile(p, move.piece, b => bonus = b);
                    UpdatePlayerList(p);

                    if (p.Finished == RicuRacuBoard.PiecesPerPlayer) { yield return Win(p); yield break; }
                    if (roll == 6 || bonus)
                    {
                        if (roll == 6) ShowMessage("Six! Roll again!", 1.0f);
                        yield return new WaitForSeconds(0.8f);
                        again = true;
                    }
                    break;
                }
            }
            yield return new WaitForSeconds(0.3f);
            turn++;
        }
    }

    // ---------- Kauliņš ----------
    IEnumerator RollDice(Player p, string extra, Action<int> result)
    {
        bool human = HumanPlays(p);
        canReroll = true;   // pārmest ar ikonu var arī bota metienu
        rerollRequested = false;
        bool rethrow = false;
        while (true)
        {
            dice.ResetDice();
            int startCount = dice.rollCount;
            if (rethrow)
            {
                dice.ComputerRoll();   // pārmešana ar ikonu – met uzreiz
            }
            else if (human)
            {
                SetTurnText(p, "Click the dice to roll!" + extra);
                dice.clickEnabled = true;
                while (dice.rollCount == startCount)
                {
                    if (rerollRequested) { rerollRequested = false; dice.ComputerRoll(); }
                    yield return null;
                }
                dice.clickEnabled = false;
            }
            else
            {
                SetTurnText(p, "is rolling..." + extra);
                yield return new WaitForSeconds(computerThinkTime);
                dice.ComputerRoll();
            }
            rethrow = false;
            PlaySound(s => s.OnDice());

            // Gaidām, kamēr kauliņš apstājas un parāda skaitli
            float waited = 0f, stable = 0f;
            int value = 0;
            while (waited < diceTimeout)
            {
                if (rerollRequested) { rerollRequested = false; rethrow = true; break; }
                waited += Time.deltaTime;
                if (dice.isLanded && int.TryParse(dice.diceFaceNumb, out value) && value >= 1 && value <= 6)
                {
                    stable += Time.deltaTime;
                    if (stable > 0.3f) break;
                }
                else stable = 0f;
                if (dice.transform.position.y < -5f) break;   // nokrita no galda
                yield return null;
            }
            PlaySound(s => s.StopDice());   // kauliņš apstājies – skaņa beidzas
            if (rethrow) continue;

            if (stable > 0.3f)
            {
                // Īss brīdis, kad var pārmest ar kauliņa ikonu (arī bota metienu)
                {
                    SetTurnText(p, human ? "Rolled " + value + "! Click the dice icon to reroll"
                                         : "rolled " + value);
                    float w = 0f;
                    while (w < rerollWindow && !rerollRequested) { w += Time.deltaTime; yield return null; }
                    if (rerollRequested) { rerollRequested = false; rethrow = true; continue; }
                }
                canReroll = false;
                result(value);
                yield break;
            }

            // Iestrēga uz šķautnes vai nokrita – metam vēlreiz
            ShowMessage("Let's roll again!", 1.0f);
            yield return new WaitForSeconds(0.8f);
        }
    }

    // ---------- Cilvēks izvēlas figūru ----------
    IEnumerator HumanChoose(Player p, List<Move> moves, Action<Move> result)
    {
        // Ja ir tikai viena iespēja – figūra iet pati
        if (moves.Count == 1)
        {
            moves[0].piece.selectable = true;
            SetTurnText(p, "Only one move!");
            yield return new WaitForSeconds(0.7f);
            moves[0].piece.selectable = false;
            result(moves[0]);
            yield break;
        }

        SetTurnText(p, "Choose a piece to move");
        choosing = moves;
        chosen = null;
        foreach (Move m in moves) m.piece.selectable = true;
        while (chosen == null) yield return null;

        Move pick = moves.Find(m => m.piece == chosen);
        foreach (Move m in moves) { m.piece.selectable = false; m.piece.SetHover(false); }
        choosing = null;
        SetHoverPiece(null);
        result(pick);
    }

#if UNITY_EDITOR
    // Tikai testēšanai Unity redaktorā: taustiņš B – tavā vietā spēlē dators
    bool autoPlay;
#endif
    bool HumanPlays(Player p)
    {
#if UNITY_EDITOR
        if (autoPlay) return false;
#endif
        return p.human;
    }

    void Update()
    {
#if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.B))
        {
            autoPlay = !autoPlay;
            if (!PauseMenuScript.IsPaused) Time.timeScale = autoPlay ? 4f : 1f;   // ātrāks tests
            ShowMessage(autoPlay ? "Autoplay ON (test)" : "Autoplay OFF", 1f);
        }
#endif
        if (choosing == null || PauseMenuScript.IsPaused) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        RicuRacuPiece over = null;
        if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            foreach (RaycastHit hit in Physics.RaycastAll(ray, 100f))
            {
                RicuRacuPiece pc = hit.collider.GetComponent<RicuRacuPiece>();
                if (pc != null && choosing.Exists(m => m.piece == pc)) { over = pc; break; }
            }
        }
        SetHoverPiece(over);

        if (over != null && Input.GetMouseButtonDown(0))
        {
            PlaySound(s => s.Click());
            if (cursor != null) cursor.ClickedButtonCursor();
            chosen = over;
        }
    }

    void SetHoverPiece(RicuRacuPiece pc)
    {
        if (hoverPiece == pc) return;
        if (hoverPiece != null) hoverPiece.SetHover(false);
        hoverPiece = pc;
        if (pc != null)
        {
            pc.SetHover(true);
            PlaySound(s => s.Hover());
            if (cursor != null) cursor.OnButtonCursor();
            // Parāda, kur figūra nonāks
            Move m = choosing.Find(x => x.piece == pc);
            if (targetMarker != null)
            {
                targetMarker.SetActive(true);
                Vector3 t = m.target <= RicuRacuBoard.FinishStep ? board.PathPoint(pc.seat, m.target) : pc.transform.position;
                targetMarker.transform.position = t + Vector3.up * 0.03f;
            }
        }
        else
        {
            if (cursor != null) cursor.DefaultCursor();
            if (targetMarker != null) targetMarker.SetActive(false);
        }
    }

    // ---------- Dators izvēlas figūru ----------
    Move ComputerChoose(List<Move> moves)
    {
        Move best = moves[0];
        float bestScore = float.MinValue;
        foreach (Move m in moves)
        {
            float score = m.target;                         // tālāk ir labāk
            if (m.victim != null) score += 100f;            // izsist pretinieku
            if (m.piece.InYard) score += 60f;               // iziet no mājām
            if (m.target > RicuRacuBoard.LastTrackStep && !m.piece.InFinish) score += 50f; // ieiet finišā
            if (m.piece.OnTrack && Danger(m.piece)) score += 25f;     // aizbēgt no briesmām
            switch (board.TypeAt(m.piece.seat, m.target))           // īpašie laukumi
            {
                case RicuRacuTileType.Rocket:
                case RicuRacuTileType.SugarWind: score += 15f; break;
                case RicuRacuTileType.Caramel:
                case RicuRacuTileType.ChocolateSlide: score -= 20f; break;
            }
            score += UnityEngine.Random.Range(0f, 5f);       // mazliet nejaušības
            if (score > bestScore) { bestScore = score; best = m; }
        }
        return best;
    }

    // Vai kāds pretinieks stāv 1–6 laukumus aiz šīs figūras
    bool Danger(RicuRacuPiece pc)
    {
        int myTrack = RicuRacuBoard.TrackIndex(pc.seat, pc.step);
        foreach (RicuRacuPiece o in allPieces)
        {
            if (o.seat == pc.seat || !o.OnTrack) continue;
            int theirs = RicuRacuBoard.TrackIndex(o.seat, o.step);
            int dist = (myTrack - theirs + RicuRacuBoard.TrackLength) % RicuRacuBoard.TrackLength;
            if (dist >= 1 && dist <= 6) return true;
        }
        return false;
    }

    // ---------- Kustība ----------
    IEnumerator DoMove(Player p, Move m)
    {
        RicuRacuPiece pc = m.piece;
        pc.SetHover(false);

        if (pc.InYard)
        {
            // Lēciens no mājām uz starta laukumu
            ShowMessage(p.name + " enters the game!", 1.0f);
            pc.body.PlayHappy();
            yield return new WaitForSeconds(0.3f);
            pc.step = 0;
            yield return pc.JumpTo(StandPoint(pc, 0), 1.4f, 0.55f);
        }
        else
        {
            pc.body.PlayWalk();
            int last = m.target;
            int walkTo = m.victim != null ? last - 1 : last;   // pēdējais solis uz pretinieka – lēciens
            while (pc.step < walkTo)
            {
                pc.step++;
                yield return pc.body.HopTo(StandPoint(pc, pc.step), false);
            }
            if (m.victim != null)
            {
                pc.step = last;
                yield return pc.JumpTo(StandPoint(pc, last), 1.0f, 0.4f);
            }
            pc.body.PlayIdle();
        }

        if (m.victim != null) yield return Capture(p, m.victim);

        if (pc.InFinish)
        {
            pc.body.PlayHappy();
            ShowMessage("Safe at home!", 1.0f);
            yield return new WaitForSeconds(0.6f);
        }
        else pc.body.PlayIdle();
    }

    // ---------- Īpašie laukumi ----------
    // Efekts darbojas vienreiz (ja raķete aizved uz citu īpašo laukumu, tas neskaitās)
    IEnumerator ApplyTile(Player p, RicuRacuPiece pc, Action<bool> extraRoll)
    {
        extraRoll(false);
        if (!pc.OnTrack) yield break;

        switch (board.TypeAt(pc.seat, pc.step))
        {
            case RicuRacuTileType.Rocket:
            {
                int target = pc.step + 3;
                if (!CanLand(p, pc, target))
                {
                    ShowMessage("The rocket is blocked!", 1.0f);
                    yield return new WaitForSeconds(0.8f);
                    break;
                }
                ShowMessage("Candy rocket! +3", 1.2f);
                PlaySound(s => s.Click());
                pc.body.PlayHappy();
                yield return new WaitForSeconds(0.4f);

                RicuRacuPiece victim = target <= RicuRacuBoard.LastTrackStep
                    ? PieceOnTrack(RicuRacuBoard.TrackIndex(p.seat, target)) : null;
                pc.step = target;
                yield return pc.JumpTo(StandPoint(pc, target), 2.2f, 0.8f);   // liels lēciens
                if (victim != null && victim.seat != pc.seat) yield return Capture(p, victim);
                if (pc.InFinish) pc.body.PlayHappy(); else pc.body.PlayIdle();
                break;
            }

            case RicuRacuTileType.SugarWind:
                pc.body.PlayHappy();
                ShowMessage("Sugar wind! Roll again!", 1.2f);
                yield return new WaitForSeconds(1.0f);
                extraRoll(true);
                break;

            case RicuRacuTileType.Caramel:
                p.badTiles++;
                p.skipNextTurn = true;
                pc.body.PlayHurt();
                ShowMessage("Sticky caramel! Skip next turn", 1.4f);
                yield return new WaitForSeconds(1.2f);
                break;

            case RicuRacuTileType.ChocolateSlide:
            {
                p.badTiles++;
                int target = Mathf.Max(0, pc.step - 3);
                while (target < pc.step && OwnPieceAt(p, pc, target)) target++;   // uz savas figūras neapstājas
                if (target == pc.step) break;

                pc.body.PlayHurt();
                ShowMessage("Chocolate slide! Back 3", 1.3f);
                yield return new WaitForSeconds(0.6f);

                RicuRacuPiece victim = PieceOnTrack(RicuRacuBoard.TrackIndex(p.seat, target));
                // Kustība atpakaļ pa laukumiem
                float oldTime = pc.body.runStepTime;
                pc.body.runStepTime = 0.2f;
                pc.body.PlayRun();
                while (pc.step > target)
                {
                    pc.step--;
                    yield return pc.body.HopTo(StandPoint(pc, pc.step), true);
                }
                pc.body.runStepTime = oldTime;
                if (victim != null && victim.seat != pc.seat) yield return Capture(p, victim);
                pc.body.PlayIdle();
                break;
            }
        }
    }

    bool CanLand(Player p, RicuRacuPiece pc, int target)
    {
        if (target > RicuRacuBoard.FinishStep) return false;
        if (target <= RicuRacuBoard.LastTrackStep)
        {
            RicuRacuPiece there = PieceOnTrack(RicuRacuBoard.TrackIndex(p.seat, target));
            return there == null || there.seat != p.seat;
        }
        foreach (RicuRacuPiece o in p.pieces)
            if (o != pc && o.InFinish && o.step > pc.step && o.step <= target) return false;
        return true;
    }

    bool OwnPieceAt(Player p, RicuRacuPiece pc, int step)
    {
        RicuRacuPiece there = PieceOnTrack(RicuRacuBoard.TrackIndex(p.seat, step));
        return there != null && there != pc && there.seat == p.seat;
    }

    // Izsistā figūra: sāpes, tad skrien atpakaļ pa ceļu un ielec mājās
    IEnumerator Capture(Player attacker, RicuRacuPiece victim)
    {
        Player owner = Owner(victim);
        attacker.captures++;
        if (owner != null) owner.timesCaptured++;

        ShowMessage("Caught you, " + (owner != null ? owner.name : "") + "!", 1.2f);
        PlaySound(s => s.Click());

        // Neliels atsitiens, lai neparklājas ar uzbrucēju
        victim.body.PlayHurt();
        Vector3 side = StandPoint(victim, victim.step) + new Vector3(0.45f, 0f, -0.3f);
        yield return victim.JumpTo(side, 0.6f, 0.3f);
        yield return new WaitForSeconds(0.45f);

        // Skrien atpakaļ (kustība atpakaļ) līdz savam startam
        victim.body.PlayRun();
        while (victim.step > 0)
        {
            victim.step--;
            yield return victim.body.HopTo(StandPoint(victim, victim.step), true);
        }
        victim.step = -1;
        yield return victim.JumpTo(StandPoint(victim, -1), 1.2f, 0.5f);
        victim.body.PlayIdle();
        if (owner != null) UpdatePlayerList(null);
    }

    // ---------- Uzvara ----------
    IEnumerator Win(Player winner)
    {
        gameOver = true;
        dice.clickEnabled = false;
        choosing = null;
        if (targetMarker != null) targetMarker.SetActive(false);
        foreach (RicuRacuPiece pc in winner.pieces) pc.body.PlayVictory();

        // Leaderboard: uzvarētājs (arī bots). Punkti: laiks, sliktie laukumi + bonuss par izsistajiem
        float seconds = Time.time - gameStartTime;
        int score = Mathf.Max(0, LeaderboardScript.CalculateScore(seconds, winner.badTiles) + winner.captures * 25);
        LeaderboardScript.AddGame(new GameRecord
        {
            game = GameRecord.GameDontGetAngry,
            name = winner.name,
            characterIndex = winner.characterIndex,
            score = score,
            seconds = seconds,
            badTiles = winner.badTiles,
            won = true,
            players = players.Count
        });

        SetTurnText(winner, "wins the game!");
        ShowMessage(winner.name + " wins!", 1.5f);
        yield return new WaitForSeconds(1.8f);
        ShowWinScreen(winner, score + " points   " + LeaderboardScript.FormatTime(seconds));
    }

    // Testam: Play režīmā Inspector logā labais klikšķis -> "Test: uzvaras ekrāns" (neko neieraksta)
    [ContextMenu("Test: uzvaras ekrāns")]
    void TestWinScreen()
    {
        if (!Application.isPlaying || players.Count == 0) return;
        StopAllCoroutines();
        gameOver = true;
        choosing = null;
        ShowWinScreen(players[0], "123 points");
    }

    // ---------- Uzvaras ekrāns ----------
    GameObject winPanel, playerListPanel;
    TMP_Text winText, winScoreText;
    Image winAvatar;
    RectTransform winRays, winAvatarRect;
    SpriteRenderer winnerSprite;
    float winShownAt;

    void ShowWinScreen(Player winner, string scoreLine)
    {
        if (winPanel == null) return;
        Time.timeScale = 1f;   // ja bija ieslēgts ātrais tests

        // Pārējais spēles UI prom
        if (turnText != null) turnText.transform.parent.gameObject.SetActive(false);
        if (hintText != null) hintText.gameObject.SetActive(false);
        if (messageText != null) messageText.gameObject.SetActive(false);
        if (playerListPanel != null) playerListPanel.SetActive(false);
        if (canvas != null)
        {
            Transform number = canvas.transform.Find("NumberBackground");
            if (number != null) number.gameObject.SetActive(false);
        }

        RicuRacuPiece hero = winner.pieces[0];
        hero.body.PlayVictory();
        winnerSprite = hero.GetComponent<SpriteRenderer>();
        if (winText != null) { winText.text = winner.name + " wins!"; winText.color = Color.Lerp(winner.color, Color.white, 0.3f); }
        if (winScoreText != null) winScoreText.text = scoreLine;

        winShownAt = Time.unscaledTime;
        winPanel.SetActive(true);
        StartCoroutine(Confetti());
    }

    void LateUpdate()
    {
        if (winPanel == null || !winPanel.activeSelf) return;
        float t = Time.unscaledTime - winShownAt;
        if (winRays != null) winRays.localRotation = Quaternion.Euler(0f, 0f, -t * 25f);
        if (winAvatarRect != null)
        {
            float s = Mathf.LerpUnclamped(0.2f, 1f, EaseOutBack(Mathf.Clamp01(t / 0.45f)));
            float flip = (winnerSprite != null && winnerSprite.flipX) ? -1f : 1f;
            winAvatarRect.localScale = new Vector3(s * flip, s, 1f);
            winAvatarRect.anchoredPosition = new Vector2(0f, 60f + Mathf.Abs(Mathf.Sin(t * 4f)) * 30f);
        }
        if (winAvatar != null && winnerSprite != null) winAvatar.sprite = winnerSprite.sprite;
    }

    // Konfekšu krāsas konfeti
    IEnumerator Confetti()
    {
        RectTransform area = (RectTransform)winPanel.transform;
        Color[] colors = { board.playerColors[0], board.playerColors[1], board.playerColors[2], board.playerColors[3], Color.white };
        List<RectTransform> bits = new List<RectTransform>();
        List<Vector3> vel = new List<Vector3>();
        for (int i = 0; i < 90; i++)
        {
            RectTransform r = NewRect("Confetti", area);
            r.SetSiblingIndex(1);
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
            r.sizeDelta = new Vector2(UnityEngine.Random.Range(12f, 20f), UnityEngine.Random.Range(20f, 32f));
            r.anchoredPosition = new Vector2(UnityEngine.Random.Range(-1000f, 1000f), UnityEngine.Random.Range(0f, 900f));
            Image img = r.gameObject.AddComponent<Image>();
            img.color = colors[UnityEngine.Random.Range(0, colors.Length)];
            img.raycastTarget = false;
            bits.Add(r);
            vel.Add(new Vector3(UnityEngine.Random.Range(-60f, 60f), UnityEngine.Random.Range(-260f, -140f), UnityEngine.Random.Range(-360f, 360f)));
        }
        float h = area.rect.height;
        while (winPanel.activeSelf)
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < bits.Count; i++)
            {
                Vector2 p = bits[i].anchoredPosition;
                p.x += (vel[i].x + Mathf.Sin(Time.unscaledTime * 2f + i) * 40f) * dt;
                p.y += vel[i].y * dt;
                if (p.y < -h - 40f) p = new Vector2(UnityEngine.Random.Range(-1000f, 1000f), 40f);
                bits[i].anchoredPosition = p;
                bits[i].localRotation = Quaternion.Euler(0f, 0f, bits[i].localEulerAngles.z + vel[i].z * dt);
            }
            yield return null;
        }
    }

    public void PlayAgain()
    {
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        if (sceneChanger != null) sceneChanger.ToMainMenu();
        else UnityEngine.SceneManagement.SceneManager.LoadScene(0);
    }

    void BuildWinPanel(RectTransform root)
    {
        RectTransform dim = NewRect("WinPanel", root);
        Stretch(dim);
        Image dimImg = dim.gameObject.AddComponent<Image>();
        dimImg.color = new Color(0.25f, 0.05f, 0.2f, 0.6f);   // rozīgi tumšs fons
        winPanel = dim.gameObject;

        winRays = NewRect("Rays", dim);
        winRays.anchorMin = winRays.anchorMax = new Vector2(0.5f, 0.5f);
        winRays.sizeDelta = new Vector2(1100f, 1100f);
        winRays.anchoredPosition = new Vector2(0f, 60f);
        Image rays = winRays.gameObject.AddComponent<Image>();
        rays.sprite = CreateRaysSprite();
        rays.color = new Color(1f, 0.75f, 0.9f, 0.55f);
        rays.raycastTarget = false;

        RectTransform ribbon = NewRect("Ribbon", dim);
        ribbon.anchorMin = ribbon.anchorMax = new Vector2(0.5f, 1f);
        ribbon.pivot = new Vector2(0.5f, 1f);
        ribbon.sizeDelta = new Vector2(900f, 260f);
        ribbon.anchoredPosition = new Vector2(0f, -10f);
        Image rImg = ribbon.gameObject.AddComponent<Image>();
        rImg.sprite = ribbonSprite;
        rImg.preserveAspect = true;
        rImg.raycastTarget = false;
        TMP_Text title = NewText("Title", ribbon, 80f, Color.white);
        title.text = "WINNER!";
        title.rectTransform.anchorMin = new Vector2(0.15f, 0.42f);
        title.rectTransform.anchorMax = new Vector2(0.85f, 0.92f);
        title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;

        winAvatarRect = NewRect("Avatar", dim);
        winAvatarRect.anchorMin = winAvatarRect.anchorMax = new Vector2(0.5f, 0.5f);
        winAvatarRect.sizeDelta = new Vector2(520f, 520f);
        winAvatar = winAvatarRect.gameObject.AddComponent<Image>();
        winAvatar.preserveAspect = true;
        winAvatar.raycastTarget = false;

        winText = NewText("WinText", dim, 96f, new Color(1f, 0.9f, 0.35f));
        RectTransform wr = winText.rectTransform;
        wr.anchorMin = wr.anchorMax = new Vector2(0.5f, 0.5f);
        wr.sizeDelta = new Vector2(1400f, 130f);
        wr.anchoredPosition = new Vector2(0f, -250f);

        winScoreText = NewText("ScoreText", dim, 44f, Color.white);
        RectTransform sr = winScoreText.rectTransform;
        sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.5f);
        sr.sizeDelta = new Vector2(1200f, 110f);
        sr.anchoredPosition = new Vector2(0f, -345f);

        NewButton("PlayAgainButton", dim, "PLAY AGAIN", new Vector2(-260f, -460f), PlayAgain);
        NewButton("MainMenuButton", dim, "MAIN MENU", new Vector2(260f, -460f), GoToMainMenu);

        winPanel.SetActive(false);
    }

    static Sprite CreateRaysSprite()
    {
        const int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - size / 2f + 0.5f, dy = y - size / 2f + 0.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / (size / 2f);
                float ang = Mathf.Atan2(dy, dx) / (Mathf.PI * 2f) + 0.5f;
                bool ray = ((int)(ang * 24f) % 2) == 0;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, ray ? Mathf.Clamp01(1f - r) : 0f));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    // Poga ar skaņām un kursoru kā pārējām pogām
    void NewButton(string name, RectTransform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform r = NewRect(name, parent);
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(400f, 125f);
        r.anchoredPosition = pos;
        Image img = r.gameObject.AddComponent<Image>();
        img.sprite = buttonSprite;
        if (buttonSprite == null) img.color = new Color(0.45f, 0.8f, 0.2f);
        Button b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(onClick);

        TMP_Text t = NewText("Text", r, 46f, Color.white);
        t.text = label;
        t.rectTransform.anchorMin = Vector2.zero;
        t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = new Vector2(20f, 14f);
        t.rectTransform.offsetMax = new Vector2(-20f, -10f);

        EventTrigger et = r.gameObject.AddComponent<EventTrigger>();
        AddTrigger(et, EventTriggerType.PointerEnter, () => { if (cursor) cursor.OnButtonCursor(); if (sounds) sounds.Hover(); });
        AddTrigger(et, EventTriggerType.PointerExit, () => { if (cursor) cursor.DefaultCursor(); });
        AddTrigger(et, EventTriggerType.PointerDown, () => { if (cursor) cursor.ClickedButtonCursor(); if (sounds) sounds.Click(); });
        AddTrigger(et, EventTriggerType.PointerUp, () => { if (cursor) cursor.OnButtonCursor(); });
    }

    static void AddTrigger(EventTrigger et, EventTriggerType type, Action action)
    {
        EventTrigger.Entry e = new EventTrigger.Entry { eventID = type };
        e.callback.AddListener(_ => action());
        et.triggers.Add(e);
    }

    // =====================================================================
    //  UI
    // =====================================================================
    // Kauliņa ikona pie skaitļa = pārmešanas poga (savā gājienā var pārmest kauliņu)
    void SetupRerollButton()
    {
        if (canvas == null) return;
        Transform reset = canvas.transform.Find("NumberBackground/ResetDice");
        if (reset == null) return;
        Button b = reset.GetComponent<Button>();
        if (b == null) b = reset.gameObject.AddComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent();   // vecā darbība prom, skaņas (EventTrigger) paliek
        b.onClick.AddListener(RequestReroll);
    }

    [Tooltip("Cik sekundes pēc metiena var pārmest ar kauliņa ikonu")]
    public float rerollWindow = 1.5f;
    bool canReroll, rerollRequested;

    public void RequestReroll()
    {
        if (canReroll && !PauseMenuScript.IsPaused) rerollRequested = true;
    }

    void CreateTargetMarker()
    {
        targetMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        targetMarker.name = "TargetMarker";
        Destroy(targetMarker.GetComponent<Collider>());
        targetMarker.transform.localScale = new Vector3(1.05f, 0.01f, 1.05f);
        if (highlightMaterial != null) targetMarker.GetComponent<MeshRenderer>().sharedMaterial = highlightMaterial;
        targetMarker.SetActive(false);
    }

    void BuildUI()
    {
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        RectTransform root = NewRect("GameUI", canvas.transform);
        Stretch(root);
        Transform pause = canvas.transform.Find("Buttons");
        if (pause != null) root.SetSiblingIndex(pause.GetSiblingIndex());

        // Lente augšā: kura gājiens
        RectTransform ribbon = NewRect("TurnRibbon", root);
        ribbon.anchorMin = ribbon.anchorMax = new Vector2(0.5f, 1f);
        ribbon.pivot = new Vector2(0.5f, 1f);
        ribbon.anchoredPosition = new Vector2(0f, -10f);
        ribbon.sizeDelta = new Vector2(680f, 180f);
        Image rImg = ribbon.gameObject.AddComponent<Image>();
        rImg.sprite = ribbonSprite;
        rImg.preserveAspect = true;
        rImg.raycastTarget = false;
        if (ribbonSprite == null) rImg.color = new Color(0.45f, 0.75f, 0.2f);

        turnText = NewText("TurnText", ribbon, 52f, Color.white);
        turnText.rectTransform.anchorMin = new Vector2(0.18f, 0.42f);
        turnText.rectTransform.anchorMax = new Vector2(0.82f, 0.92f);
        turnText.rectTransform.offsetMin = turnText.rectTransform.offsetMax = Vector2.zero;

        hintText = NewText("HintText", root, 34f, Color.white);
        RectTransform hr = hintText.rectTransform;
        hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 1f);
        hr.pivot = new Vector2(0.5f, 1f);
        hr.anchoredPosition = new Vector2(0f, -175f);
        hr.sizeDelta = new Vector2(900f, 60f);

        messageText = NewText("MessageText", root, 90f, Color.white);
        RectTransform mr = messageText.rectTransform;
        mr.anchorMin = mr.anchorMax = new Vector2(0.5f, 0.5f);
        mr.sizeDelta = new Vector2(1500f, 200f);
        mr.anchoredPosition = new Vector2(0f, 120f);
        messageText.gameObject.SetActive(false);

        BuildPlayerList(root);
        BuildWinPanel(root);
    }

    // Spēlētāju saraksts kreisajā pusē: krāsa, vārds, cik figūras finišā
    void BuildPlayerList(RectTransform root)
    {
        if (circleSprite == null) circleSprite = CreateCircleSprite();
        RectTransform panel = NewRect("PlayerList", root);
        panel.anchorMin = panel.anchorMax = new Vector2(0f, 1f);
        panel.pivot = new Vector2(0f, 1f);
        panel.anchoredPosition = new Vector2(15f, -15f);
        panel.sizeDelta = new Vector2(360f, 40f + players.Count * 62f);
        playerListPanel = panel.gameObject;
        Image bg = panel.gameObject.AddComponent<Image>();
        bg.sprite = panelSprite;
        bg.type = panelSprite != null && panelSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        bg.color = panelSprite != null ? Color.white : new Color(1f, 1f, 1f, 0.8f);
        bg.raycastTarget = false;

        for (int i = 0; i < players.Count; i++)
        {
            Player p = players[i];
            float y = -50f - i * 62f;

            RectTransform dot = NewRect("Dot", panel);
            dot.anchorMin = dot.anchorMax = new Vector2(0f, 1f);
            dot.sizeDelta = new Vector2(42f, 42f);
            dot.anchoredPosition = new Vector2(45f, y);
            Image d = dot.gameObject.AddComponent<Image>();
            d.sprite = circleSprite;
            d.color = p.color;
            d.raycastTarget = false;

            TMP_Text t = NewText("Name", panel, 32f, Color.white);
            t.alignment = TextAlignmentOptions.Left;
            RectTransform tr = t.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0f, 1f);
            tr.pivot = new Vector2(0f, 0.5f);
            tr.sizeDelta = new Vector2(270f, 56f);
            tr.anchoredPosition = new Vector2(78f, y);
            p.listText = t;
        }
        UpdatePlayerList(null);
    }

    Player current;

    void UpdatePlayerList(Player now)
    {
        if (now != null) current = now;
        foreach (Player p in players)
        {
            if (p.listText == null) continue;
            string arrow = p == current ? "> " : "";
            p.listText.text = arrow + p.name + "  " + p.Finished + "/4";
            p.listText.color = p == current ? new Color(1f, 0.92f, 0.4f) : Color.white;
        }
    }

    void SetTurnText(Player p, string hint)
    {
        if (turnText != null) { turnText.text = p.name; turnText.color = Color.Lerp(p.color, Color.white, 0.35f); }
        if (hintText != null) hintText.text = hint;
    }

    void ShowMessage(string text, float seconds)
    {
        if (messageText == null) return;
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(text, seconds));
    }

    IEnumerator MessageRoutine(string text, float seconds)
    {
        messageText.text = text;
        messageText.gameObject.SetActive(true);
        RectTransform r = messageText.rectTransform;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.2f;
            r.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, EaseOutBack(Mathf.Clamp01(t)));
            yield return null;
        }
        r.localScale = Vector3.one;
        messageText.alpha = 1f;
        yield return new WaitForSeconds(seconds);
        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.25f;
            messageText.alpha = 1f - t;
            yield return null;
        }
        messageText.gameObject.SetActive(false);
        messageText.alpha = 1f;
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    TMP_Text NewText(string name, Transform parent, float size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        if (textMaterial != null) t.fontSharedMaterial = textMaterial;
        t.fontSize = size;
        t.enableAutoSizing = true;
        t.fontSizeMin = 18f;
        t.fontSizeMax = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = color;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    // Balts aplis ar tumšu maliņu (krāsu iedod Image.color)
    static Sprite CreateCircleSprite()
    {
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                float a = Mathf.Clamp01((1f - r) * size / 2f);
                Color c = r > 0.82f ? new Color(0.35f, 0.2f, 0.1f, a) : new Color(1f, 1f, 1f, a);
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    void PlaySound(Action<SoundEffectScript> play)
    {
        if (sounds != null) play(sounds);
    }

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            T tmp = list[i]; list[i] = list[j]; list[j] = tmp;
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
