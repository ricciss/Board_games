using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ChooseCharacterScript : MonoBehaviour
{
    public GameObject[] characters;
    int characterIndex;

    public GameObject inputField;
    string characterName;

    // Spēlētāju skaita dropdown (TMP_Dropdown)
    public TMP_Dropdown playerCountDropdown;
    const int MinPlayers = 1;
    const int MaxPlayersCircus = 7;
    const int MaxPlayersRicuRacu = 4;     // Riču raču spēlē līdz 4 spēlētājiem
    public int playerCount = 1;

    // Spēles izvēle: 0 = Cirks, 1 = Riču raču
    public TMP_Dropdown gameDropdown;
    public const int GameCircus = 0;
    public const int GameRicuRacu = 1;
    int selectedGame = GameCircus;

    int MaxPlayers => selectedGame == GameRicuRacu ? MaxPlayersRicuRacu : MaxPlayersCircus;

    public SceneChangerScript sceneChangerScript;

    void Awake()
    {
        characterIndex = 0;
        foreach (GameObject character in characters)
        {
            character.SetActive(false);
        }
        characters[characterIndex].SetActive(true);

        selectedGame = Mathf.Clamp(PlayerPrefs.GetInt("SelectedGame", GameCircus), GameCircus, GameRicuRacu);
        SetupGameDropdown();
        SetupPlayerCountDropdown();
        if (playerCountDropdown != null)
            playerCountDropdown.onValueChanged.AddListener(OnPlayerCountChanged);
    }

    void SetupGameDropdown()
    {
        if (gameDropdown == null) return;
        gameDropdown.ClearOptions();
        gameDropdown.AddOptions(new List<string> { "Circus", "Don't Get Angry" });
        // Garais nosaukums vienā rindā – fonts pats samazinās, ja neietilpst
        FitOneLine(gameDropdown.captionText);
        FitOneLine(gameDropdown.itemText);
        gameDropdown.SetValueWithoutNotify(selectedGame);
        gameDropdown.RefreshShownValue();
        gameDropdown.onValueChanged.AddListener(OnGameChanged);
    }

    static void FitOneLine(TMP_Text text)
    {
        if (text == null) return;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.fontSizeMax = text.fontSize;
        text.fontSizeMin = Mathf.Max(6f, text.fontSize * 0.5f);
        text.enableAutoSizing = true;
    }

    public void OnGameChanged(int index)
    {
        selectedGame = Mathf.Clamp(index, GameCircus, GameRicuRacu);
        // Spēlētāju skaita saraksts mainās: Cirks 1–7, Riču raču 1–4
        SetupPlayerCountDropdown();
    }

    void SetupPlayerCountDropdown()
    {
        if (playerCountDropdown == null) return;

        // Aizpilda dropdown ar opcijām 1..MaxPlayers
        playerCountDropdown.ClearOptions();
        List<string> options = new List<string>();
        for (int i = MinPlayers; i <= MaxPlayers; i++)
        {
            options.Add(i == 1 ? "1 player" : i + " players");
        }
        playerCountDropdown.AddOptions(options);

        // Ielādē iepriekš saglabāto vērtību (ja ir)
        int saved = playerCount > MinPlayers ? playerCount : PlayerPrefs.GetInt("PlayerCount", MinPlayers);
        playerCount = Mathf.Clamp(saved, MinPlayers, MaxPlayers);
        playerCountDropdown.SetValueWithoutNotify(playerCount - MinPlayers);
        playerCountDropdown.RefreshShownValue();
    }

    public void OnPlayerCountChanged(int index)
    {
        // Dropdown indekss 0 = 1 spēlētājs, 6 = 7 spēlētāji
        playerCount = Mathf.Clamp(index + MinPlayers, MinPlayers, MaxPlayers);
    }

    public void NextCharacter()
    {
        characters[characterIndex].SetActive(false);
        characterIndex++;
        if (characterIndex == characters.Length)
            characterIndex = 0;

        characters[characterIndex].SetActive(true);
    }

    public void previousCharacter()
    {
        characters[characterIndex].SetActive(false);
        characterIndex--;
        if (characterIndex == -1)
            characterIndex = characters.Length - 1;

        characters[characterIndex].SetActive(true);
    }

    public void Play()
    {
        characterName = inputField.GetComponent<TMP_InputField>().text;

        // Drošībai vēlreiz nolasa dropdown vērtību
        if (playerCountDropdown != null)
            OnPlayerCountChanged(playerCountDropdown.value);

        if (characterName.Length > 2)
        {
            PlayerPrefs.SetInt("SelectedCharacter", characterIndex);
            PlayerPrefs.SetString("PlayerName", characterName);
            PlayerPrefs.SetInt("PlayerCount", playerCount);
            PlayerPrefs.SetInt("SelectedGame", selectedGame);
            PlayerPrefs.Save();
            StartCoroutine(sceneChangerScript.Delay("play", characterIndex, characterName, playerCount));
        }
        else
            inputField.GetComponent<TMP_InputField>().Select();
    }
}