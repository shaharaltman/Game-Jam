using System.Collections;
using UnityEngine;

// Controls the main menu, the instructions and the background music
public class MainMenuScript : MonoBehaviour
{
    [SerializeField] private GameObject instructionsPanel;
    [SerializeField] private GameObject menuCanvas;
    [SerializeField] private GameManager gameManager;
    public static bool gameStarted;

    private AudioSource backgroundsound;
    [SerializeField] private AudioClip menuSoundClip;
    [SerializeField] private AudioClip gameSoundClip;
    [SerializeField] private float menuMusicStartTime = 30f;

    private Coroutine musicRoutine;

    // Shows the menu and pauses the game, or starts directly after Try Again
    private void Start()
    {
        backgroundsound = GetComponent<AudioSource>();
        backgroundsound.loop = true;

        if (gameStarted)
        {
            PlayGame();
        }
        else
        {
            Time.timeScale = 0f;
            PlayMusic(menuSoundClip, menuMusicStartTime);
        }
    }

    // PLAY button: removes the menu, switches the music and starts the game
    public void PlayGame()
    {
        gameStarted = true;
        Time.timeScale = 1f;
        Destroy(menuCanvas);
        PlayMusic(gameSoundClip, 0f);
        gameManager.StartGame();
    }

    // HOW TO PLAY button: shows the instructions
    public void ShowInstructions()
    {
        instructionsPanel.SetActive(true);
    }

    // X button: hides the instructions
    public void HideInstructions()
    {
        instructionsPanel.SetActive(false);
    }

    // Switches the background music safely (also on WebGL, where clips load asynchronously)
    private void PlayMusic(AudioClip clip, float startTime)
    {
        if (clip == null) return;
        if (musicRoutine != null) StopCoroutine(musicRoutine);
        backgroundsound.Stop();
        musicRoutine = StartCoroutine(PlayWhenLoaded(clip, startTime));
    }

    private IEnumerator PlayWhenLoaded(AudioClip clip, float startTime)
    {
        if (clip.loadState != AudioDataLoadState.Loaded)
        {
            clip.LoadAudioData();
        }

        // Wait (in real time, because the menu sets timeScale to 0) until the clip is ready
        while (clip.loadState == AudioDataLoadState.Loading ||
               clip.loadState == AudioDataLoadState.Unloaded)
        {
            yield return null;
        }

        if (clip.loadState == AudioDataLoadState.Failed)
        {
            Debug.LogError("Background music failed to load: " + clip.name, this);
            yield break;
        }

        backgroundsound.clip = clip;
        backgroundsound.Play();

        // Seek only after Play, and only inside the clip length
        if (startTime > 0f && startTime < clip.length)
        {
            backgroundsound.time = startTime;
        }

        musicRoutine = null;
    }
}
