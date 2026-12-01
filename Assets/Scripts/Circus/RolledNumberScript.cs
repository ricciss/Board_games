using TMPro;
using UnityEngine;

public class RolledNumberScript : MonoBehaviour
{
    DiceRollScript diceRollScript;
    [SerializeField]
    TMP_Text rolledNumberText;
    void Awake()
    {
        diceRollScript = FindFirstObjectByType<DiceRollScript>();
    }

    // Update is called once per frame
    void Update()
    {
        if (diceRollScript != null && rolledNumberText != null)
            if (diceRollScript.isLanded)
                rolledNumberText.text = diceRollScript.diceFaceNumb;
            else
                rolledNumberText.text = "?";
        else
            Debug.LogWarning("RolledNumberScript: DiceRollScript or rolledNumberText is not assigned");
    }
}
