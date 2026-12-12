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

            backgroundsound.clip = menuSoundClip;
            backgroundsound.time = 30f;
            backgroundsound.Play();
        }
    }

    // PLAY button: removes the menu, switches the music and starts the game
    public void PlayGame()
    {
        gameStarted = true;
        Time.timeScale = 1f;
        Destroy(menuCanvas);
        backgroundsound.Stop();
        backgroundsound.clip = gameSoundClip;
        backgroundsound.Play();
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

    
}