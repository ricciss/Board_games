using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
//  SASNIEGUMI (LEADERBOARD)
//  Katra nospēlētā spēle = viena rinda: vārds, punkti, laiks, sliktie laukumi.
//  Rezultāti glabājas failā achievements.json (nevis PlayerPrefs),
//  lai tie nepazustu, kad spēle izsauc PlayerPrefs.DeleteAll().
//
//  Tabulā: tēls, spēlētāja vārds un iegūtie punkti.
//  Punkti (CalculateScore) = 1000
//    - 1 punkts par katru patērēto spēles sekundi
//    - 50 punkti par katru neveiksmīgā (sliktā) laukuma apmeklējumu
// =====================================================================

[Serializable]
public class GameRecord
{
    public const string GameCircus = "Circus";
    public const string GameDontGetAngry = "DontGetAngry";

    public string game;        // kura spēle (vecajiem ierakstiem tukšs = Circus)
    public string name;
    public int characterIndex;
    public int score;
    public float seconds;      // patērētais spēles laiks (bez pauzes)
    public int badTiles;       // cik reizes uzkāpa uz slikta laukuma
    public bool won;
    public int players;
    public string date;
}

[Serializable]
public class LeaderboardData
{
    public List<GameRecord> games = new List<GameRecord>();
}

public class LeaderboardScript : MonoBehaviour
{
    // ------------------------------------------------------------------
    //  DATI (static – var izsaukt no jebkuras ainas)
    // ------------------------------------------------------------------
    const string FileName = "achievements.json";
    static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    public const int StartPoints = 1000;
    public const int TimePenaltyPerSecond = 1;
    public const int BadTilePenalty = 50;

    // Punkti: ņemts vērā tikai patērētais laiks un neveiksmīgo laukumu skaits
    public static int CalculateScore(float seconds, int badTiles)
    {
        int score = StartPoints - Mathf.RoundToInt(seconds) * TimePenaltyPerSecond - badTiles * BadTilePenalty;
        return Mathf.Max(0, score);
    }

    public static LeaderboardData Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                LeaderboardData data = JsonUtility.FromJson<LeaderboardData>(File.ReadAllText(FilePath));
                if (data != null && data.games != null) return data;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Leaderboard: neizdevās nolasīt failu – " + e.Message);
        }
        return new LeaderboardData();
    }

    public static void Save(LeaderboardData data)
    {
        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning("Leaderboard: neizdevās saglabāt failu – " + e.Message);
        }
    }

    // Izsauc Circus aina, kad spēle beidzas
    public static void AddGame(GameRecord record)
    {
        if (record == null || string.IsNullOrWhiteSpace(record.name)) return;
        record.name = record.name.Trim();
        if (string.IsNullOrEmpty(record.date)) record.date = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
        LeaderboardData data = Load();
        data.games.Add(record);
        Save(data);
    }

    public static void ClearAll()
    {
        Save(new LeaderboardData());
    }

    // Kārtība: vairāk punktu -> ātrāks laiks
    public static List<GameRecord> GetSorted()
    {
        List<GameRecord> list = Load().games;
        list.Sort((a, b) =>
        {
            int c = b.score.CompareTo(a.score);
            if (c != 0) return c;
            return a.seconds.CompareTo(b.seconds);
        });
        return list;
    }

    public static string FormatTime(float seconds)
    {
        int s = Mathf.Max(0, Mathf.RoundToInt(seconds));
        return (s / 60) + ":" + (s % 60).ToString("00");
    }

    // ------------------------------------------------------------------
    //  UI (uzliec uz ScriptHolder Leaderboard ainā)
    // ------------------------------------------------------------------
    [Header("Kur zīmēt tabulu (tukšs objekts uz Panel)")]
    public RectTransform table;

    [Header("Izskats")]
    public TMP_FontAsset font;               // Cooper Black Regular SDF
    public Sprite rowSprite;                 // nav obligāts, piem. GUI_19 (zaļā josla)
    public Sprite headerSprite;              // nav obligāts, piem. GUI_23 (tumšā josla)
    public Sprite[] medals = new Sprite[3];  // nav obligāti: zelts, sudrabs, bronza (GUI_4, GUI_5, GUI_6)

    [Header("Tēli (tādā pašā secībā kā ChooseCharacterScript)")]
    public Sprite[] characterSprites;        // ja ievilkti – rāda tēla bildi
    public string[] characterNames;          // ja nav bilžu – rāda nosaukumu

    [Header("Paskaidrojums par punktiem zem tabulas (nav obligāts)")]
    public TMP_Text scoreInfoText;

    public int maxRows = 8;
    public float rowHeight = 62f;
    public float rowSpacing = 10f;
    public float fontSize = 34f;
    public Color textColor = new Color(0.10f, 0.12f, 0.05f);
    public Color headerTextColor = Color.white;
    public Color rowColor = Color.white;                       // tonis rindas bildei
    public Color rowColorNoSprite = new Color(1f, 1f, 1f, 0.35f);

    [Header("Notīrīšanas poga (nav obligāta)")]
    public Button clearButton;
    public Text clearButtonText;             // pogas teksts (Text (Legacy))
    public string clearText = "CLEAR";
    public string confirmText = "SURE?";

    // Kolonnu robežas (0 = tabulas kreisā mala, 1 = labā mala)
    static readonly Vector2 ColRank = new Vector2(0.00f, 0.10f);
    static readonly Vector2 ColChar = new Vector2(0.10f, 0.24f);
    static readonly Vector2 ColName = new Vector2(0.26f, 0.58f);
    static readonly Vector2 ColScore = new Vector2(0.58f, 0.80f);
    static readonly Vector2 ColTime = new Vector2(0.80f, 1.00f);

    // Ja Inspector logā nav ievilktas bildes/nosaukumi
    static readonly string[] DefaultCharacterNames =
        { "Evil Man", "Angel", "Angel 2", "Golem", "Orc", "Warrior", "Warrior 2" };

    bool waitingForConfirm;
    Coroutine confirmRoutine;

    void Start()
    {
        if (clearButton != null) clearButton.onClick.AddListener(OnClearPressed);
        if (clearButtonText != null) clearButtonText.text = clearText;
        if (scoreInfoText != null)
            scoreInfoText.text = "Points = " + StartPoints + " - " + TimePenaltyPerSecond +
                                 " per second - " + BadTilePenalty + " per bad tile";
        Rebuild();
    }

    // Uzzīmē tabulu no jauna
    public void Rebuild()
    {
        if (table == null)
        {
            Debug.LogWarning("Leaderboard: nav ievilkts 'Table' objekts.");
            return;
        }

        for (int i = table.childCount - 1; i >= 0; i--)
            Destroy(table.GetChild(i).gameObject);

        List<GameRecord> list = GetSorted();

        // Virsraksta rinda
        RectTransform header = CreateRow("Header", 0, headerSprite, headerSprite != null ? Color.white : new Color(0f, 0f, 0f, 0.25f));
        CreateText(header, "#", ColRank, TextAlignmentOptions.Center, headerTextColor);
        CreateText(header, "Hero", ColChar, TextAlignmentOptions.Center, headerTextColor);
        CreateText(header, "Name", ColName, TextAlignmentOptions.MidlineLeft, headerTextColor);
        CreateText(header, "Points", ColScore, TextAlignmentOptions.Center, headerTextColor);
        CreateText(header, "Time", ColTime, TextAlignmentOptions.Center, headerTextColor);

        if (list.Count == 0) return;   // vēl neviens nav spēlējis – tabula paliek tukša

        int count = Mathf.Min(maxRows, list.Count);
        for (int i = 0; i < count; i++)
        {
            GameRecord e = list[i];
            RectTransform row = CreateRow("Row " + (i + 1), i + 1, rowSprite,
                                          rowSprite != null ? rowColor : rowColorNoSprite);

            // Vieta: medaļa top 3, citiem numurs
            if (i < 3 && medals != null && i < medals.Length && medals[i] != null)
                CreateIcon(row, medals[i], ColRank);
            else
                CreateText(row, (i + 1).ToString(), ColRank, TextAlignmentOptions.Center, textColor);

            // Tēls: bilde, ja ir; citādi nosaukums; citādi numurs
            int ci = e.characterIndex;
            if (characterSprites != null && ci >= 0 && ci < characterSprites.Length && characterSprites[ci] != null)
                CreateIcon(row, characterSprites[ci], ColChar);
            else if (characterNames != null && ci >= 0 && ci < characterNames.Length && !string.IsNullOrEmpty(characterNames[ci]))
                CreateText(row, characterNames[ci], ColChar, TextAlignmentOptions.Center, textColor);
            else if (ci >= 0 && ci < DefaultCharacterNames.Length)
                CreateText(row, DefaultCharacterNames[ci], ColChar, TextAlignmentOptions.Center, textColor);
            else
                CreateText(row, "-", ColChar, TextAlignmentOptions.Center, textColor);

            CreateText(row, e.name, ColName, TextAlignmentOptions.MidlineLeft, textColor);
            CreateText(row, e.score + " P", ColScore, TextAlignmentOptions.Center, textColor);
            CreateText(row, FormatTime(e.seconds), ColTime, TextAlignmentOptions.Center, textColor);
        }
    }

    // ---------- Notīrīšana ar apstiprinājumu ----------
    public void OnClearPressed()
    {
        if (!waitingForConfirm)
        {
            // Pirmais klikšķis – prasa apstiprinājumu
            waitingForConfirm = true;
            if (clearButtonText != null) clearButtonText.text = confirmText;
            confirmRoutine = StartCoroutine(CancelConfirmAfter(3f));
            return;
        }

        // Otrais klikšķis – notīra
        if (confirmRoutine != null) StopCoroutine(confirmRoutine);
        waitingForConfirm = false;
        if (clearButtonText != null) clearButtonText.text = clearText;
        ClearAll();
        Rebuild();
    }

    IEnumerator CancelConfirmAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        waitingForConfirm = false;
        if (clearButtonText != null) clearButtonText.text = clearText;
    }

    // ---------- Testēšanai ----------
    // Inspector: labais klikšķis uz LeaderboardScript virsraksta -> "Pievienot testa rezultātus"
    [ContextMenu("Pievienot testa rezultātus")]
    void AddTestResults()
    {
        string[] names = { "Rihards", "Anna", "Janis", "Liga", "Peteris", "Marta" };
        for (int p = 0; p < names.Length; p++)
        {
            float secs = UnityEngine.Random.Range(80f, 400f);
            int bad = UnityEngine.Random.Range(0, 5);
            AddGame(new GameRecord
            {
                name = names[p], characterIndex = p % 7, seconds = secs, badTiles = bad, players = 2,
                score = CalculateScore(secs, bad)
            });
        }
        Debug.Log("Leaderboard: pievienoti testa rezultāti (" + FilePath + ")");
        if (Application.isPlaying) Rebuild();
    }

    [ContextMenu("Notīrīt visus rezultātus")]
    void ClearFromMenu()
    {
        ClearAll();
        Debug.Log("Leaderboard: notīrīts.");
        if (Application.isPlaying) Rebuild();
    }

    // ---------- UI palīgfunkcijas ----------
    RectTransform CreateRow(string name, int index, Sprite sprite, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(table, false);

        RectTransform r = (RectTransform)go.transform;
        r.anchorMin = new Vector2(0f, 1f);
        r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(0.5f, 1f);
        r.sizeDelta = new Vector2(0f, rowHeight);
        r.anchoredPosition = new Vector2(0f, -index * (rowHeight + rowSpacing));

        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return r;
    }

    void CreateText(RectTransform row, string text, Vector2 column, TextAlignmentOptions align, Color color)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(row, false);

        RectTransform r = (RectTransform)go.transform;
        r.anchorMin = new Vector2(column.x, 0f);
        r.anchorMax = new Vector2(column.y, 1f);
        r.offsetMin = new Vector2(8f, 4f);
        r.offsetMax = new Vector2(-8f, -4f);

        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.color = color;
        t.alignment = align;
        t.enableAutoSizing = true;
        t.fontSizeMin = 18f;
        t.fontSizeMax = fontSize;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.raycastTarget = false;
    }

    void CreateIcon(RectTransform row, Sprite sprite, Vector2 column)
    {
        GameObject go = new GameObject("Medal", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(row, false);

        RectTransform r = (RectTransform)go.transform;
        r.anchorMin = new Vector2(column.x, 0f);
        r.anchorMax = new Vector2(column.y, 1f);
        // Tēlu bildēs ir daudz tukšas vietas, tāpēc ikona nedaudz iziet ārpus rindas
        r.offsetMin = new Vector2(2f, -16f);
        r.offsetMax = new Vector2(-2f, 16f);

        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
    }
}