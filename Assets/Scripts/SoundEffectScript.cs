using UnityEngine;

public class SoundEffectScript : MonoBehaviour
{
    public AudioClip[] audioClips;
    public AudioSource effectsSource;

    const string VolumeKey = "SfxVolume";

    // Kopīgs efektu skaļums visām ainām (saglabājas arī pēc spēles aizvēršanas)
    public static float Volume
    {
        get { return PlayerPrefs.GetFloat(VolumeKey, 1f); }
        set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); }
    }

    void Play(int index)
    {
        if (effectsSource == null || audioClips == null || index >= audioClips.Length) return;
        if (audioClips[index] == null) return;

        effectsSource.PlayOneShot(audioClips[index], Volume);
    }

    public void Hover() { Play(0); }
    public void Click() { Play(1); }

    // Kauliņa skaņai savs avots, lai to var apturēt, kad kauliņš apstājas
    AudioSource diceSource;
    Coroutine diceFade;

    public void OnDice()
    {
        if (audioClips == null || audioClips.Length < 3 || audioClips[2] == null) return;
        if (diceSource == null)
        {
            diceSource = gameObject.AddComponent<AudioSource>();
            diceSource.playOnAwake = false;
            if (effectsSource != null)
            {
                diceSource.outputAudioMixerGroup = effectsSource.outputAudioMixerGroup;
                diceSource.spatialBlend = effectsSource.spatialBlend;
            }
        }
        if (diceFade != null) { StopCoroutine(diceFade); diceFade = null; }
        diceSource.clip = audioClips[2];
        diceSource.volume = Volume;
        diceSource.Play();
    }

    // Izsauc, kad kauliņš apstājies – skaņa ātri izdziest
    public void StopDice()
    {
        if (diceSource == null || !diceSource.isPlaying || diceFade != null) return;
        diceFade = StartCoroutine(FadeOutDice());
    }

    System.Collections.IEnumerator FadeOutDice()
    {
        float start = diceSource.volume;
        for (float t = 0f; t < 0.15f; t += Time.unscaledDeltaTime)
        {
            diceSource.volume = Mathf.Lerp(start, 0f, t / 0.15f);
            yield return null;
        }
        diceSource.Stop();
        diceSource.volume = Volume;
        diceFade = null;
    }
}