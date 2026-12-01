using UnityEngine;

public enum TileType
{
    Normal,
    Start,
    Finish,
    Boost,      // labais: aizskrien uz priekšu
    ExtraRoll,  // labais: met vēlreiz
    Trap,       // sliktais: atkāpjas atpakaļ
    SkipTurn    // sliktais: izlaiž nākamo gājienu
}

// Viens spēles laukums. Secību nosaka vieta Hierarchy logā (BoardPath bērni).
public class BoardTile : MonoBehaviour
{
    public TileType type = TileType.Normal;
    [Tooltip("Cik laukumus pārvietoties (Boost / Trap)")]
    public int amount = 3;
    [Tooltip("Laukuma virsma (puse no augstuma)")]
    public float standHeight = 0.175f;

    public Vector3 StandPoint => transform.position + Vector3.up * standHeight;

    public bool IsGood => type == TileType.Boost || type == TileType.ExtraRoll;
    public bool IsBad => type == TileType.Trap || type == TileType.SkipTurn;

    public string Label
    {
        get
        {
            switch (type)
            {
                case TileType.Start: return "START";
                case TileType.Finish: return "FINISH";
                case TileType.Boost: return "+" + amount;
                case TileType.ExtraRoll: return "AGAIN";
                case TileType.Trap: return "-" + amount;
                case TileType.SkipTurn: return "SKIP";
                default: return "";
            }
        }
    }
}
