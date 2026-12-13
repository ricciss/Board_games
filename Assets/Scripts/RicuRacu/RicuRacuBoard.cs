using UnityEngine;

// Īpašie laukumi uz apļa
public enum RicuRacuTileType
{
    Normal,
    Rocket,          // paātrina: aizlec 3 laukumus uz priekšu
    SugarWind,       // paātrina: met vēlreiz
    Caramel,         // kavē: nākamais gājiens tiek izlaists
    ChocolateSlide,  // kavē: noslīd 3 laukumus atpakaļ
}

// Riču raču laukuma dati: aplis (40 laukumi), 4 finiša laukumi katrai krāsai, mājas un centrs.
// Laukumu uzbūvē Tools -> Riču raču -> 3. Uzbūvēt laukumu, kas aizpilda šos masīvus.
//
// Katra spēlētāja ceļš (solis 0..43):
//   0..39  – aplis, sākot no spēlētāja starta laukuma (40 laukumi)
//   40..43 – spēlētāja krāsas finiša laukumi (43 – pats dziļākais)
public class RicuRacuBoard : MonoBehaviour
{
    public const int TrackLength = 40;
    public const int HomeLength = 4;
    public const int LastTrackStep = 39;
    public const int FinishStep = 43;
    public const int PiecesPerPlayer = 4;

    [Tooltip("Apļa laukumi pēc kārtas (40)")]
    public Transform[] track = new Transform[TrackLength];
    [Tooltip("Finiša laukumi: spēlētājs * 4 + laukums")]
    public Transform[] homeColumns = new Transform[4 * HomeLength];
    [Tooltip("Vietas mājās: spēlētājs * 4 + figūra")]
    public Transform[] yardSlots = new Transform[4 * PiecesPerPlayer];
    [Tooltip("Apļa laukumu veidi (40)")]
    public RicuRacuTileType[] trackTypes = new RicuRacuTileType[TrackLength];

    [Tooltip("Kūka centrā (tikai dekorācija)")]
    public Transform center;

    [Tooltip("Spēlētāju krāsas: rozā, zaļa, dzeltena, zila")]
    public Color[] playerColors =
    {
        new Color(1f, 0.45f, 0.65f),
        new Color(0.35f, 0.85f, 0.55f),
        new Color(1f, 0.85f, 0.25f),
        new Color(0.35f, 0.55f, 1f),
    };

    // Starta laukums uz apļa katram spēlētājam (0 – kreisā puse, tālāk pulksteņrādītāja virzienā)
    public static int StartIndex(int player) => (10 * player) % TrackLength;

    // Apļa laukuma numurs (vai -1, ja figūra jau ir ceļā uz centru)
    public static int TrackIndex(int player, int step)
    {
        if (step < 0 || step > LastTrackStep) return -1;
        return (StartIndex(player) + step) % TrackLength;
    }

    public Transform PathCell(int player, int step)
    {
        if (step <= LastTrackStep) return track[TrackIndex(player, step)];
        return homeColumns[player * HomeLength + Mathf.Min(step - LastTrackStep - 1, HomeLength - 1)];
    }

    public Vector3 PathPoint(int player, int step) => PathCell(player, step).position;

    public Vector3 YardPoint(int player, int piece) => yardSlots[player * PiecesPerPlayer + piece].position;

    // Laukuma veids, uz kura stāv figūra (finišā un mājās – parasts)
    public RicuRacuTileType TypeAt(int player, int step)
    {
        int t = TrackIndex(player, step);
        if (t < 0 || trackTypes == null || t >= trackTypes.Length) return RicuRacuTileType.Normal;
        return trackTypes[t];
    }
}
