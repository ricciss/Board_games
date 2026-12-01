using UnityEngine;
using System.IO;

public class PlayerScript : MonoBehaviour
{

    public GameObject[] playerPrefabs;
    int characterIndex;
    public GameObject spawnPoint;
    int[] otherPlayers;
    int otherPlayersIndex;
    private const string playerNameTxt = "playernames";
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        characterIndex = PlayerPrefs.GetInt("SelectedCharacter", 0);
        GameObject mainCharacter = Instantiate(playerPrefabs[characterIndex], spawnPoint.transform.position, Quaternion.identity);
        string mainName = PlayerPrefs.GetString("PlayerName", "PlayerName");
        GetNameScript(mainCharacter).SetPlayerName(mainName);
        if (BoardGameManager.Instance != null)
            BoardGameManager.Instance.RegisterPlayer(mainCharacter, mainName, true, characterIndex);
        otherPlayers = new int[PlayerPrefs.GetInt("PlayerCount")];
        string[] nameArray = ReadLinesFromFile(playerNameTxt);

        // Datora spēlētājiem – tikai vēl neizmantoti tēli un vārdi (neatkārtojas)
        System.Collections.Generic.List<int> freeCharacters = new System.Collections.Generic.List<int>();
        for (int c = 0; c < playerPrefabs.Length; c++)
            if (c != characterIndex) freeCharacters.Add(c);
        Shuffle(freeCharacters);

        System.Collections.Generic.List<string> freeNames = new System.Collections.Generic.List<string>();
        foreach (string n in nameArray)
            if (!string.Equals(n.Trim(), mainName.Trim(), System.StringComparison.OrdinalIgnoreCase) && !freeNames.Contains(n.Trim()))
                freeNames.Add(n.Trim());
        Shuffle(freeNames);

        for(int i=0; i<otherPlayers.Length-1; i++)
        {
            spawnPoint.transform.position += new Vector3(0.2f, 0f, 0.08f);
            // Ja spēlētāju vairāk nekā tēlu, tikai tad tēli var atkārtoties
            otherPlayersIndex = freeCharacters.Count > 0
                ? freeCharacters[i % freeCharacters.Count]
                : Random.Range(0, playerPrefabs.Length);
            GameObject character = Instantiate(
                playerPrefabs[otherPlayersIndex],
                spawnPoint.transform.position,
                Quaternion.identity);
            string botName = i < freeNames.Count ? freeNames[i] : "Player " + (i + 2);
            GetNameScript(character).SetPlayerName(botName);
            if (BoardGameManager.Instance != null)
                BoardGameManager.Instance.RegisterPlayer(character, botName, false, otherPlayersIndex);
        }
    }
    static void Shuffle<T>(System.Collections.Generic.List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T tmp = list[i]; list[i] = list[j]; list[j] = tmp;
        }
    }

    // Dažiem tēlu prefabiem nav NameScript – tad to pievienojam
    NameScript GetNameScript(GameObject character)
    {
        NameScript ns = character.GetComponent<NameScript>();
        if (ns == null) ns = character.AddComponent<NameScript>();
        return ns;
    }

    string[] ReadLinesFromFile(string playerNameTxt)
    {
        TextAsset textAsset = Resources.Load<TextAsset>(playerNameTxt);

        if(textAsset != null)
        {
            return textAsset.text.Split(new[] {'\r', '\n'}, System.StringSplitOptions.RemoveEmptyEntries);
        }
        else
        {
            Debug.LogError("Failed to load player names from " + playerNameTxt);
            return new string[0];
        }
    }
}
