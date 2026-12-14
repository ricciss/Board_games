using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Galvenā spēles loģika Circus ainā:
// gājieni pa kārtai, kauliņa mešana, kustība pa laukumiem, labie/sliktie laukumi, uzvara.
public class BoardGameManager : MonoBehaviour
{
    public static BoardGameManager Instance { get; private set; }

    [Header("Laukums un kauliņš")]
    public Transform boardPath;               // BoardTile objekti secībā
    public DiceRollScript dice;

    [Header("Spēlētāji")]
    [Tooltip("Ja ieslēgts – pārējie spēlētāji met kauliņu paši (dators). Ja izslēgts – visi spēlē ar klikšķi.")]
    public bool othersAreComputer = true;
    public float computerThinkTime = 0.9f;
    [Tooltip("Cik ilgi gaidīt kauliņu, pirms to automātiski metīs vēlreiz (ja iestrēdzis)")]
    public float diceTimeout = 8f;

    [Header("Izskats (UI)")]
    public Canvas canvas;
    public TMP_FontAsset font;
    public Material textMaterial;             // PauseText Outline
    public Sprite ribbonSprite;
    public Sprite panelSprite;
    public Sprite buttonSprite;
    public Sprite arrowSprite;

    [Header("Citi")]
    public SceneChangerScript sceneChanger;
    public SoundEffectScript sounds;
    public CursorScript cursor;

    readonly List<PlayerPiece> players = new List<PlayerPiece>();
    readonly List<BoardTile> tiles = new List<BoardTile>();
    bool gameOver;
    float gameStartTime;   // spēles laiks (Time.time neskaita pauzi)

    // UI
    TMP_Text turnText, hintText, messageText;
    GameObject winPanel;
    TMP_Text winText;
    Transform marker;
    Coroutine messageRoutine;

    static readonly Color TextDark = new Color(0.10f, 0.12f, 0.05f);

    void Awake()
    {
        Instance = this;
    }

    // Izsauc PlayerScript, kad izveido tēlu
    public void RegisterPlayer(GameObject go, string playerName, bool isHuman, int characterIndex)
    {
        PlayerPiece p = go.GetComponent<PlayerPiece>();
        if (p == null) p = go.AddComponent<PlayerPiece>();
        p.playerName = playerName;
        p.isHuman = isHuman || !othersAreComputer;
        p.characterIndex = characterIndex;
        players.Add(p);
    }

    IEnumerator Start()
    {
        // Pagaidām, kamēr PlayerScript izveido tēlus
        yield return null;
        yield return null;

        CollectTiles();
        if (tiles.Count < 2)
        {
            Debug.LogError("BoardGameManager: nav laukumu! Palaid Tools -> Board Game -> Uzbūvēt spēles laukumu.");
            yield break;
        }
        if (players.Count == 0)
        {
            Debug.LogError("BoardGameManager: nav spēlētāju (PlayerScript neizveidoja tēlus).");
            yield break;
        }

        if (dice == null) dice = FindFirstObjectByType<DiceRollScript>();
        if (dice == null)
        {
            Debug.LogError("BoardGameManager: ainā nav kauliņa (DiceRollScript).");
            yield break;
        }
        // Skripta kontrolē kauliņš: klikšķis ir atļauts tikai cilvēka gājienā
        dice.clickEnabled = false;

        BuildUI();
        SetupRerollButton();

        foreach (PlayerPiece p in players)
        {
            p.tileIndex = 0;
            p.transform.position = Spot(p, 0);
            p.PlayIdle();
        }
        LayoutTile(0, true);

        ShowMessage("Let's play!", 1.2f);
        yield return new WaitForSeconds(1.3f);
        yield return GameLoop();
    }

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

    void CollectTiles()
    {
        tiles.Clear();
        if (boardPath == null) return;
        foreach (Transform child in boardPath)
        {
            BoardTile t = child.GetComponent<BoardTile>();
            if (t != null && t.gameObject.activeInHierarchy) tiles.Add(t);
        }
    }

    int LastTile => tiles.Count - 1;

    // Vieta, kur tēls stāv uz laukuma (kājas uz virsmas)
    Vector3 Spot(PlayerPiece p, int index)
    {
        return tiles[index].StandPoint + Vector3.up * p.FeetOffset;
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
            PlayerPiece p = players[turn % players.Count];

            if (p.skipNextTurn)
            {
                p.skipNextTurn = false;
                SetTurnText(p, p.playerName + " skips this turn");
                ShowMessage(p.playerName + " skips a turn!", 1.4f);
                yield return new WaitForSeconds(1.6f);
                turn++;
                continue;
            }

            bool rollAgain;
            do
            {
                rollAgain = false;
                SetMarker(p);

                int roll = 0;
                yield return RollDice(p, r => roll = r);

                ShowMessage(p.playerName + " rolled " + roll + "!", 1.1f);
                yield return new WaitForSeconds(0.6f);

                yield return MovePlayer(p, roll, false);
                if (p.tileIndex >= LastTile) { yield return Win(p); yield break; }

                // Laukuma efekts (darbojas vienreiz – ja efekts aizved uz citu īpašo laukumu, tas neskaitās)
                BoardTile tile = tiles[p.tileIndex];
                switch (tile.type)
                {
                    case TileType.Boost:
                        ShowMessage("Speed boost! +" + tile.amount, 1.4f);
                        PlaySound(s => s.Click());
                        yield return new WaitForSeconds(0.8f);
                        yield return MovePlayer(p, tile.amount, true);
                        break;

                    case TileType.ExtraRoll:
                        p.PlayHappy();
                        ShowMessage("Lucky! Roll again!", 1.4f);
                        yield return new WaitForSeconds(1.2f);
                        rollAgain = true;
                        break;

                    case TileType.Trap:
                        p.badTiles++;
                        p.PlayHurt();
                        ShowMessage("Oh no! Back " + tile.amount, 1.4f);
                        yield return new WaitForSeconds(1.0f);
                        yield return MovePlayer(p, -tile.amount, false);
                        break;

                    case TileType.SkipTurn:
                        p.badTiles++;
                        p.PlayHurt();
                        ShowMessage("Stuck! Skip next turn", 1.4f);
                        p.skipNextTurn = true;
                        yield return new WaitForSeconds(1.2f);
                        break;
                }

                if (p.tileIndex >= LastTile) { yield return Win(p); yield break; }
                yield return new WaitForSeconds(0.4f);
            }
            while (rollAgain && !gameOver);

            turn++;
        }
    }

    // ---------- Kauliņš ----------
    IEnumerator RollDice(PlayerPiece p, Action<int> result)
    {
        bool human = p.isHuman;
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
                SetTurnText(p, "Click the dice to roll!");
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
                SetTurnText(p, "is rolling...");
                yield return new WaitForSeconds(computerThinkTime);
                dice.ComputerRoll();
            }
            rethrow = false;
            PlaySound(s => s.OnDice());

            // Gaidām, kamēr kauliņš apstājas un parāda skaitli
            float waited = 0f, stableFor = 0f;
            int value = 0;
            while (waited < diceTimeout)
            {
                if (rerollRequested) { rerollRequested = false; rethrow = true; break; }
                waited += Time.deltaTime;
                if (dice.isLanded && int.TryParse(dice.diceFaceNumb, out value) && value >= 1 && value <= 6)
                {
                    stableFor += Time.deltaTime;
                    if (stableFor > 0.3f) break;
                }
                else stableFor = 0f;
                if (dice.transform.position.y < -5f) break;   // nokrita no galda
                yield return null;
            }
            PlaySound(s => s.StopDice());   // kauliņš apstājies – skaņa beidzas
            if (rethrow) continue;

            if (stableFor > 0.3f)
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

    // ---------- Kustība ----------
    IEnumerator MovePlayer(PlayerPiece p, int steps, bool run)
    {
        if (steps == 0) yield break;
        int dir = steps > 0 ? 1 : -1;
        int from = p.tileIndex;

        if (run) p.PlayRun(); else p.PlayWalk();

        bool bounced = false;
        for (int i = 0; i < Mathf.Abs(steps); i++)
        {
            int next = p.tileIndex + dir;
            // Uzmests vairāk nekā vajag līdz finišam -> atlikušos soļus iet atpakaļ
            if (next > LastTile)
            {
                dir = -1;
                next = p.tileIndex + dir;
                if (!bounced) ShowMessage("Too far! Back you go!", 1.2f);
                bounced = true;
            }
            if (next < 0) break;
            p.tileIndex = next;
            yield return p.HopTo(Spot(p, next), run);
        }

        p.PlayIdle();
        LayoutTile(from, false);
        LayoutTile(p.tileIndex, false);
        SetMarker(p);
        yield return new WaitForSeconds(0.2f);
    }

    // Ja uz viena laukuma ir vairāki tēli, tos izvieto aplī, lai nepārklājas
    void LayoutTile(int index, bool instant)
    {
        List<PlayerPiece> here = players.FindAll(x => x.tileIndex == index);
        if (here.Count == 0) return;
        float radius = here.Count == 1 ? 0f : 0.3f;

        for (int i = 0; i < here.Count; i++)
        {
            float a = (i / (float)here.Count) * Mathf.PI * 2f;
            Vector3 target = Spot(here[i], index) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
            if (instant) here[i].transform.position = target;
            else StartCoroutine(here[i].SlideTo(target, 0.15f));
        }
    }

    // ---------- Uzvara ----------
    IEnumerator Win(PlayerPiece winner)
    {
        gameOver = true;
        if (dice != null) dice.clickEnabled = false;
        if (marker != null) marker.gameObject.SetActive(false);

        // Leaderboard tabulā tiek ierakstīts UZVARĒTĀJS (arī tad, ja tas ir bots).
        // Punkti: ņemts vērā patērētais laiks un uzvarētāja sliktie laukumi.
        float seconds = Time.time - gameStartTime;
        int score = LeaderboardScript.CalculateScore(seconds, winner.badTiles);
        LeaderboardScript.AddGame(new GameRecord
        {
            game = GameRecord.GameCircus,
            name = winner.playerName,
            characterIndex = winner.characterIndex,
            score = score,
            seconds = seconds,
            badTiles = winner.badTiles,
            won = true,
            players = players.Count
        });
        string scoreLines = score + " points";

        ShowMessage(winner.playerName + " wins!", 1.5f);
        StartCoroutine(Celebrate(winner));
        yield return new WaitForSeconds(1.8f);

        ShowWinScreen(winner, scoreLines);
    }

    IEnumerator Celebrate(PlayerPiece p)
    {
        // Uzvarētājs rāda savu uzvaras animāciju (no tēla bildēm)
        p.PlayVictory();
        yield break;
    }

    // Testam: Play režīmā Inspector logā labais klikšķis uz BoardGameManager -> "Test: uzvaras ekrāns"
    // (rezultātu Leaderboard tabulā neieraksta)
    [ContextMenu("Test: uzvaras ekrāns")]
    void TestWinScreen()
    {
        if (!Application.isPlaying || players.Count == 0) return;
        StopAllCoroutines();
        gameOver = true;
        if (marker != null) marker.gameObject.SetActive(false);
        ShowWinScreen(players[0], players[0].playerName + ": " +
                      LeaderboardScript.CalculateScore(Time.time - gameStartTime, players[0].badTiles) + " points");
    }

    // ---------- Uzvaras ekrāns ----------
    PlayerPiece winnerPiece;
    SpriteRenderer winnerSprite;
    Image winAvatar;
    RectTransform winRays, winAvatarRect;
    TMP_Text winScoreText;
    float winShownAt;

    void ShowWinScreen(PlayerPiece winner, string scoreLines)
    {
        if (winPanel == null) return;

        // Pārējais spēles UI prom, paliek tikai uzvaras ekrāns
        if (turnText != null) turnText.transform.parent.gameObject.SetActive(false);
        if (hintText != null) hintText.gameObject.SetActive(false);
        if (messageText != null) messageText.gameObject.SetActive(false);
        if (canvas != null)
        {
            Transform number = canvas.transform.Find("NumberBackground");
            if (number != null) number.gameObject.SetActive(false);
        }

        winnerPiece = winner;
        winnerSprite = winner.GetComponent<SpriteRenderer>();
        winner.PlayVictory();   // avatārs ekrāna vidū rāda uzvaras animāciju

        if (winText != null) winText.text = winner.playerName + " wins!";
        if (winScoreText != null) winScoreText.text = scoreLines;

        winShownAt = Time.unscaledTime;
        winPanel.SetActive(true);
        StartCoroutine(Confetti());
    }

    void Update()
    {
        if (winPanel == null || !winPanel.activeSelf) return;
        float t = Time.unscaledTime - winShownAt;

        // Rotējoši stari aiz avatāra
        if (winRays != null) winRays.localRotation = Quaternion.Euler(0f, 0f, -t * 25f);

        // Avatārs: "izlec" un tad lēkā
        if (winAvatarRect != null)
        {
            float pop = Mathf.Clamp01(t / 0.45f);
            float s = Mathf.LerpUnclamped(0.2f, 1f, EaseOutBack(pop));
            float flip = (winnerSprite != null && winnerSprite.flipX) ? -1f : 1f;
            winAvatarRect.localScale = new Vector3(s * flip, s, 1f);
            winAvatarRect.anchoredPosition = new Vector2(0f, 60f + Mathf.Abs(Mathf.Sin(t * 4f)) * 30f);
        }
        // Avatāra bilde = tēla pašreizējais animācijas kadrs
        if (winAvatar != null && winnerSprite != null) winAvatar.sprite = winnerSprite.sprite;
    }

    IEnumerator Confetti()
    {
        RectTransform area = (RectTransform)winPanel.transform;
        Color[] colors =
        {
            new Color(1f, 0.3f, 0.3f), new Color(1f, 0.85f, 0.2f), new Color(0.4f, 0.9f, 0.35f),
            new Color(0.35f, 0.7f, 1f), new Color(0.9f, 0.45f, 1f), Color.white
        };
        List<RectTransform> pieces = new List<RectTransform>();
        List<Vector3> vel = new List<Vector3>();   // x, y ātrums + griešanās
        for (int i = 0; i < 90; i++)
        {
            RectTransform r = NewRect("Confetti", area);
            r.SetSiblingIndex(1);   // aiz paneļa satura
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
            r.sizeDelta = new Vector2(UnityEngine.Random.Range(12f, 20f), UnityEngine.Random.Range(20f, 32f));
            r.anchoredPosition = new Vector2(UnityEngine.Random.Range(-1000f, 1000f), UnityEngine.Random.Range(0f, 900f));
            Image img = r.gameObject.AddComponent<Image>();
            img.color = colors[UnityEngine.Random.Range(0, colors.Length)];
            img.raycastTarget = false;
            pieces.Add(r);
            vel.Add(new Vector3(UnityEngine.Random.Range(-60f, 60f), UnityEngine.Random.Range(-260f, -140f), UnityEngine.Random.Range(-360f, 360f)));
        }

        float h = area.rect.height;
        while (winPanel.activeSelf)
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < pieces.Count; i++)
            {
                RectTransform r = pieces[i];
                Vector2 p = r.anchoredPosition;
                p.x += (vel[i].x + Mathf.Sin(Time.unscaledTime * 2f + i) * 40f) * dt;
                p.y += vel[i].y * dt;
                if (p.y < -h - 40f) p = new Vector2(UnityEngine.Random.Range(-1000f, 1000f), 40f);   // atkal no augšas
                r.anchoredPosition = p;
                r.localRotation = Quaternion.Euler(0f, 0f, r.localEulerAngles.z + vel[i].z * dt);
            }
            yield return null;
        }
    }

    public void PlayAgain()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        if (sceneChanger != null) sceneChanger.ToMainMenu();
        else SceneManager.LoadScene(0);
    }

    // =====================================================================
    //  UI
    // =====================================================================
    void BuildUI()
    {
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        RectTransform root = NewRect("GameUI", canvas.transform);
        Stretch(root);
        // Zem pauzes loga, lai pauze paliek virspusē
        Transform pause = canvas.transform.Find("Buttons");
        if (pause != null) root.SetSiblingIndex(pause.GetSiblingIndex());

        // Lente ar gājiena tekstu
        RectTransform ribbon = NewRect("TurnRibbon", root);
        ribbon.anchorMin = ribbon.anchorMax = new Vector2(0.5f, 1f);
        ribbon.pivot = new Vector2(0.5f, 1f);
        ribbon.anchoredPosition = new Vector2(0f, -10f);
        ribbon.sizeDelta = new Vector2(820f, 220f);
        Image rImg = ribbon.gameObject.AddComponent<Image>();
        rImg.sprite = ribbonSprite;
        rImg.preserveAspect = true;
        rImg.raycastTarget = false;
        if (ribbonSprite == null) rImg.color = new Color(0.45f, 0.75f, 0.2f);

        turnText = NewText("TurnText", ribbon, 52f, Color.white);
        RectTransform tr = turnText.rectTransform;
        tr.anchorMin = new Vector2(0.18f, 0.42f);
        tr.anchorMax = new Vector2(0.82f, 0.92f);
        tr.offsetMin = tr.offsetMax = Vector2.zero;

        hintText = NewText("HintText", root, 34f, Color.white);
        RectTransform hr = hintText.rectTransform;
        hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 1f);
        hr.pivot = new Vector2(0.5f, 1f);
        hr.anchoredPosition = new Vector2(0f, -215f);
        hr.sizeDelta = new Vector2(900f, 60f);

        // Liels paziņojums ekrāna vidū
        messageText = NewText("MessageText", root, 90f, Color.white);
        RectTransform mr = messageText.rectTransform;
        mr.anchorMin = mr.anchorMax = new Vector2(0.5f, 0.5f);
        mr.sizeDelta = new Vector2(1500f, 200f);
        mr.anchoredPosition = new Vector2(0f, 120f);
        messageText.gameObject.SetActive(false);

        BuildWinPanel(root);

        // Bultiņa virs spēlētāja, kura gājiens
        if (arrowSprite != null)
        {
            GameObject m = new GameObject("TurnMarker");
            SpriteRenderer sr = m.AddComponent<SpriteRenderer>();
            sr.sprite = arrowSprite;
            m.transform.localScale = Vector3.one * 0.35f;
            marker = m.transform;
        }
    }

    void BuildWinPanel(RectTransform root)
    {
        // Pelēcīgs fons pāri visam (kā pauzē)
        RectTransform dim = NewRect("WinPanel", root);
        Stretch(dim);
        Image dimImg = dim.gameObject.AddComponent<Image>();
        dimImg.color = new Color(0f, 0f, 0f, 0.6f);
        winPanel = dim.gameObject;

        // Rotējoši dzelteni stari
        winRays = NewRect("Rays", dim);
        winRays.anchorMin = winRays.anchorMax = new Vector2(0.5f, 0.5f);
        winRays.sizeDelta = new Vector2(1100f, 1100f);
        winRays.anchoredPosition = new Vector2(0f, 60f);
        Image rays = winRays.gameObject.AddComponent<Image>();
        rays.sprite = CreateRaysSprite();
        rays.color = new Color(1f, 0.85f, 0.3f, 0.55f);
        rays.raycastTarget = false;

        // Lente ar "WINNER!"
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

        // Uzvarētāja avatārs (animēts) ekrāna vidū
        winAvatarRect = NewRect("Avatar", dim);
        winAvatarRect.anchorMin = winAvatarRect.anchorMax = new Vector2(0.5f, 0.5f);
        winAvatarRect.sizeDelta = new Vector2(520f, 520f);
        winAvatar = winAvatarRect.gameObject.AddComponent<Image>();
        winAvatar.preserveAspect = true;
        winAvatar.raycastTarget = false;

        // "Vārds wins!"
        winText = NewText("WinText", dim, 96f, new Color(1f, 0.9f, 0.35f));
        RectTransform wr = winText.rectTransform;
        wr.anchorMin = wr.anchorMax = new Vector2(0.5f, 0.5f);
        wr.sizeDelta = new Vector2(1400f, 130f);
        wr.anchoredPosition = new Vector2(0f, -250f);

        // Punkti
        winScoreText = NewText("ScoreText", dim, 44f, Color.white);
        RectTransform sr = winScoreText.rectTransform;
        sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.5f);
        sr.sizeDelta = new Vector2(1200f, 110f);
        sr.anchoredPosition = new Vector2(0f, -345f);

        NewButton("PlayAgainButton", dim, "PLAY AGAIN", new Vector2(-260f, -460f), PlayAgain);
        NewButton("MainMenuButton", dim, "MAIN MENU", new Vector2(260f, -460f), GoToMainMenu);

        winPanel.SetActive(false);
    }

    // Stari no centra (saules stari) – uzzīmēti ar kodu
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
                float a = ray ? Mathf.Clamp01(1f - r) : 0f;   // izgaist uz malām
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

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
        RectTransform tr = t.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(20f, 14f);
        tr.offsetMax = new Vector2(-20f, -10f);

        // Skaņas un kursors kā pārējām pogām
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

    void SetTurnText(PlayerPiece p, string hint)
    {
        if (turnText != null) turnText.text = p.playerName;
        if (hintText != null) hintText.text = hint;
    }

    void SetMarker(PlayerPiece p)
    {
        if (marker == null) return;
        marker.gameObject.SetActive(true);
        currentMarked = p;
    }

    PlayerPiece currentMarked;

    void LateUpdate()
    {
        // Bultiņa lidinās virs tēla, kura gājiens
        if (marker != null && currentMarked != null && marker.gameObject.activeSelf)
        {
            Camera cam = Camera.main;
            // Virs galvas un vārda
            float top = currentMarked.targetHeight - currentMarked.FeetOffset + 0.75f;
            marker.position = currentMarked.transform.position + Vector3.up * (top + Mathf.Sin(Time.time * 4f) * 0.08f);
            if (cam != null) marker.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, -90f);
        }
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

        // "Izlec" un pēc tam pazūd
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.2f;
            float s = Mathf.LerpUnclamped(0.5f, 1f, EaseOutBack(Mathf.Clamp01(t)));
            r.localScale = Vector3.one * s;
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

    void PlaySound(Action<SoundEffectScript> play)
    {
        if (sounds != null) play(sounds);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
