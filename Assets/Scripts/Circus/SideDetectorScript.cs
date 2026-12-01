using UnityEngine;

public class SideDetectorScript : MonoBehaviour
{
    DiceRollScript diceRollScript;

    void Awake()
    {
        diceRollScript = FindFirstObjectByType<DiceRollScript>();
    }

    private void OnTriggerStay(Collider other)
    {
        if (diceRollScript != null)
        {
            if (diceRollScript.GetComponent<Rigidbody>().linearVelocity == Vector3.zero)
            {
                diceRollScript.isLanded = true;
                diceRollScript.diceFaceNumb = other.name;
            }
            else
                diceRollScript.isLanded = false;
        }
        else
            Debug.LogError("DiceRollScript not found in the scene");
    }
}
