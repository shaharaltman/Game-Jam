using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Controls the whole game: platforms, keys, lasers, door, score, combo, camera, lives and win/lose
public class GameManager : MonoBehaviour
{
    [Header("Platforms and keys")]
    [SerializeField] private GameObject platformPrefab;
    [SerializeField] private GameObject keyPrefab;
    [SerializeField] private Transform firstPlatformPoint;
    [SerializeField, Min(1)] private int platformsPerKey = 10;
    [SerializeField, Min(1)] private int keysToWin = 10;
    [SerializeField, Min(0.1f)] private float verticalSpacing = 1.5f;
    [SerializeField] private float horizontalSpacing = 1.5f;
    [SerializeField] private float keyHeightOffset = 0.55f;
    [SerializeField, Min(0f)] private float platformSpawnAhead = 2f;
    
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private int pointsPerPlatform = 10;

    private int highestPlatformReached;
    private Dictionary<Collider2D, int> platformNumbers = new Dictionary<Collider2D, int>();

    [Header("Combo")]
    [SerializeField] private int skipBonus = 5;
    [SerializeField, Min(0.1f)] private float comboTime = 3f;
    [SerializeField] private Image comboMeter;
    [SerializeField] private TextMeshProUGUI comboText;
    [SerializeField] private GameObject comboStarsPrefab;
    [SerializeField, Min(0.1f)] private float comboStarsTime = 0.6f;
    [SerializeField, Min(0.05f)] private float starsInterval = 0.1f;
    [SerializeField, Min(0.1f)] private float bonusTextTime = 1f;

    private int bonusScore;
    private int comboPlatforms;
    private int comboBonus;
    private float comboTimer;
    private float starsTimer;
    private float bonusTextTimer;

    [Header("Air keys")]
    [SerializeField] private float airKeyChance = 0.5f;
    [SerializeField] private float airKeyHeight = 1.8f;
    [SerializeField] private float airKeyOffsetX = 1.5f;

    [Header("Lasers")]
    [SerializeField] private LaserScript laserPrefab;
    [SerializeField, Min(1)] private int platformsPerLaser = 5;
    [SerializeField] private float laserHeightOffset = 1.5f;

    [Header("Door")]
    [SerializeField] private GameObject doorPrefab;
    [SerializeField] private float doorHeightOffset = 1f;
    [SerializeField, Min(0.1f)] private float enterSpeed = 2f;
    [SerializeField, Min(0.1f)] private float enterDuration = 1f;
    [SerializeField, Min(0f)] private float doorOpenDistance = 2f;
    private bool doorOpened;
    [SerializeField, Min(0f)] private float winDelay = 1.5f;

    private bool enteringDoor;
    private bool playerInside;
    private float enterTimer;

    [Header("Player and HUD")]
    [SerializeField] private Transform player;
    [SerializeField] private Heart heartPrefab;
    [SerializeField] private Transform heartsParent;
    [SerializeField, Min(1)] private int startingLives = 3;
    [SerializeField] private TextMeshProUGUI keyCounterText;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject winPanel;
    [SerializeField, Min(0f)] private float fallMargin = 1f;

    [Header("Camera and background")]
    [SerializeField] private Camera levelCamera;
    [SerializeField, Min(0.1f)] private float cameraRiseSpeed = 6f;
    [SerializeField] private SpriteRenderer firstBackground;
    [SerializeField] private SpriteRenderer secondBackground;
    [SerializeField] private Transform leftWall;
    [SerializeField] private Transform rightWall;
    [SerializeField, Min(0f)] private float autoRiseStartSpeed = 0.3f;
    [SerializeField, Min(0f)] private float autoRiseIncrease = 0.02f;
    [SerializeField, Min(0f)] private float autoRiseMaxSpeed = 1.5f;
    private float autoRiseSpeed;
    
    [Header("Sounds")] 
    [SerializeField] private AudioSource backgroundMusic;
    [SerializeField] private AudioClip doorEnter;
    [SerializeField] private AudioClip laserTouch;
    [SerializeField] private AudioClip gameWin;
    [SerializeField] private AudioClip die;
    [SerializeField] private AudioClip comboJump;
    [SerializeField] private AudioClip getKey;
    private AudioSource soundFX;

    private float[] platformXOffsets = { 0f, 1f, 0f, -1f };
    private List<Heart> hearts = new List<Heart>();
    private Queue<GameObject> activePlatforms = new Queue<GameObject>();

    private GameObject currentDoor;
    private int platformsCreated;
    private int keys;
    private float cameraPlayerOffsetY;
    private float cameraTargetY;
    private bool canSpawnPlatforms;
    private bool gameEnded;
    private bool gameRunning;
    
    

    // Empty on purpose - the game starts only from StartGame (PLAY / Try Again)
    private void Start()
    {
    }

    // Starts the game: creates the hearts, resets the HUD and prepares the camera
    public void StartGame()
    {
        gameRunning = true;
        soundFX = GetComponent<AudioSource>();
        
        CreateHearts();
        UpdateKeyCounter();
        UpdateScoreText();
        UpdateComboText();
        autoRiseSpeed = autoRiseStartSpeed;

        canSpawnPlatforms = platformPrefab != null &&
                            firstPlatformPoint != null &&
                            verticalSpacing > 0f;

        if (!canSpawnPlatforms)
        {
            Debug.LogError("Assign Platform Prefab and First Platform Point, and use positive Vertical Spacing.", this);
        }

        if (levelCamera != null)
        {
            cameraTargetY = levelCamera.transform.position.y;

            if (player != null)
            {
                cameraPlayerOffsetY = cameraTargetY - player.position.y;
            }
        }
    }

    // Runs every frame after movement: moves the camera, checks falling, spawns and removes platforms and opens the door
    private void LateUpdate()
    {
        if (!gameRunning || gameEnded || levelCamera == null)
        {
            return;
        }

        if (enteringDoor)
        {
            EnterDoor();
            return;
        }

        UpdateComboMeter();

        Vector3 cameraPosition = levelCamera.transform.position;

        // Follow the player when he jumps above the camera
        if (player != null && player.position.y > cameraTargetY)
        {
            cameraTargetY = player.position.y;
        }
        // After the first landing the camera keeps rising by itself and gets faster
        if (highestPlatformReached > 0)
        {
            autoRiseSpeed = Mathf.Min(
                autoRiseSpeed + autoRiseIncrease * Time.deltaTime,
                autoRiseMaxSpeed
            );
            cameraTargetY += autoRiseSpeed * Time.deltaTime;
        }

        cameraPosition.y = Mathf.MoveTowards(
            cameraPosition.y,
            cameraTargetY,
            cameraRiseSpeed * Time.deltaTime
        );

        levelCamera.transform.position = cameraPosition;

        float cameraBottom = cameraPosition.y -
                             levelCamera.orthographicSize;

        // The player fell below the screen - game over
        if (player != null &&
            player.position.y < cameraBottom - fallMargin)
        {
            PlaySound(die);
            EndGame();
            return;
        }

        float cameraTop = cameraPosition.y +
                          levelCamera.orthographicSize;

        SpawnPlatformsUpTo(cameraTop + platformSpawnAhead);
        RemovePlatformsBelow(cameraBottom);
        MoveBackground(cameraBottom);
        MoveWalls(cameraPosition.y);

        // Open the door only when the player is close to it
        if (!doorOpened && currentDoor != null && player != null &&
            Vector3.Distance(player.position, currentDoor.transform.position) < doorOpenDistance)
        {
            doorOpened = true;
            currentDoor.GetComponent<Animator>().SetTrigger("Open");
        }
    }

    // Called when the player lands - moves the camera target up to the player
    public void OnPlayerLanded()
    {
        if (gameEnded || levelCamera == null || player == null)
        {
            return;
        }

        cameraTargetY = Mathf.Max(
            cameraTargetY,
            player.position.y + cameraPlayerOffsetY
        );
    }

    // Moves the background tiles up so the background never ends
    private void MoveBackground(float cameraBottomY)
    {
        if (firstBackground == null || secondBackground == null)
        {
            return;
        }

        Bounds tile = firstBackground.bounds;
        float height = tile.size.y;

        if (height <= 0f)
        {
            return;
        }

        float tilesToMove = Mathf.Floor(
            (cameraBottomY - tile.min.y) / height
        );

        firstBackground.transform.position +=
            Vector3.up * (tilesToMove * height);

        secondBackground.transform.position =
            firstBackground.transform.position +
            Vector3.up * height;
    }

    // Keeps both side walls at the camera height
    private void MoveWalls(float cameraY)
    {
        MoveWall(leftWall, cameraY);
        MoveWall(rightWall, cameraY);
    }

    // Moves one wall to the camera height
    private void MoveWall(Transform wall, float cameraY)
    {
        if (wall != null)
        {
            wall.position = new Vector3(
                wall.position.x,
                cameraY,
                wall.position.z
            );
        }
    }

    // Creates new platforms above the camera until the given height
    private void SpawnPlatformsUpTo(float highestY)
    {
        if (!canSpawnPlatforms)
        {
            return;
        }

        Vector3 start = firstPlatformPoint.position;

        while (start.y + platformsCreated * verticalSpacing <= highestY)
        {
            float xOffset =
                platformXOffsets[
                    platformsCreated % platformXOffsets.Length
                ] * horizontalSpacing;

            Vector3 position = start + new Vector3(
                xOffset,
                platformsCreated * verticalSpacing,
                0f
            );

            GameObject platform = Instantiate(
                platformPrefab,
                position,
                Quaternion.identity
            );

            activePlatforms.Enqueue(platform);
            platformsCreated++;
            
            Collider2D surface = platform.GetComponent<Collider2D>();
            platformNumbers[surface] = platformsCreated;

            // After all keys are collected the next platform gets the door
            if (keys >= keysToWin)
            {
                CreateDoor(position, platform);
            }
            else if (keyPrefab != null &&
                     platformsCreated % platformsPerKey == 0)
            {
                CreateKey(position, platform);
            }
            else if (laserPrefab != null &&
                     platformsCreated % platformsPerLaser == 0)
            {
                CreateLaser(position, platform);
            }
        }
    }

    // Creates a key on the platform or floating in the air above it
    private void CreateKey(
        Vector3 platformPosition,
        GameObject platform)
    {
        Vector3 keyPosition;

        if (Random.value < airKeyChance)
        {
            float offsetX = Random.Range(
                -airKeyOffsetX,
                airKeyOffsetX
            );

            keyPosition = platformPosition + new Vector3(
                offsetX,
                airKeyHeight,
                0f
            );
        }
        else
        {
            keyPosition = platformPosition +
                          Vector3.up * keyHeightOffset;
        }

        GameObject key = Instantiate(
            keyPrefab,
            keyPosition,
            Quaternion.identity
        );

        key.transform.SetParent(platform.transform, true);
    }

    // Creates a laser above the platform and connects it to the GameManager
    private void CreateLaser(
        Vector3 platformPosition,
        GameObject platform)
    {
        Vector3 laserPosition = platformPosition +
                                Vector3.up * laserHeightOffset;

        LaserScript laser = Instantiate(
            laserPrefab,
            laserPosition,
            Quaternion.identity
        );

        laser.gameManager = this;

        laser.transform.SetParent(
            platform.transform,
            true
        );
    }

    // Creates the exit door on the platform (only once)
    private void CreateDoor(
        Vector3 platformPosition,
        GameObject platform)
    {
        if (doorPrefab == null || currentDoor != null)
        {
            return;
        }

        Vector3 doorPosition = platformPosition +
                               Vector3.up * doorHeightOffset;

        currentDoor = Instantiate(
            doorPrefab,
            doorPosition,
            Quaternion.identity
        );

        // Connect the door to the GameManager
        DoorScript door = currentDoor.GetComponent<DoorScript>();

        if (door != null)
        {
            door.gameManager = this;
        }

        currentDoor.transform.SetParent(
            platform.transform,
            true
        );
    }

    // Destroys platforms (with their keys and lasers) only when they are completely below the camera
    private void RemovePlatformsBelow(float cameraBottom)
    {
        while (activePlatforms.Count > 0)
        {
            GameObject platform = activePlatforms.Peek();

            if (platform == null)
            {
                activePlatforms.Dequeue();
                continue;
            }

            // Find the highest point of the platform and everything on it (key, laser, door)
            float platformTop = platform.transform.position.y;

            foreach (SpriteRenderer sprite in platform.GetComponentsInChildren<SpriteRenderer>())
            {
                platformTop = Mathf.Max(platformTop, sprite.bounds.max.y);
            }

            if (platformTop >= cameraBottom)
            {
                break;
            }

            activePlatforms.Dequeue();
            Collider2D surface = platform.GetComponent<Collider2D>();
            platformNumbers.Remove(surface);
            Destroy(platform);
        }
    }

    // Adds a collected key, updates the counter and plays the key sound
    public void AddKey()
    {
        if (keys < keysToWin)
        {
            keys++;
            UpdateKeyCounter();
            PlaySound(getKey);
        }
    }

    // Plays a sound effect on the GameManager audio source
    public void PlaySound(AudioClip clip)
    {
        soundFX.clip = clip;
        soundFX.Play();
    }

    // Called when the player touches the door - starts the door entering
    public void ReachDoor()
    {
        // Win only after collecting all required keys
        if (gameEnded || enteringDoor || keys < keysToWin)
        {
            return;
        }

        EndCombo();
        enteringDoor = true;

        if (player != null)
        {
            player.GetComponent<PlayerScript>().enabled = false;
            player.GetComponent<Rigidbody2D>().simulated = false;
            player.GetComponent<Animator>().SetTrigger("EnterDoor");
            PlaySound(doorEnter);
        }
    }

    // Moves the player into the door, closes it and then shows the win screen
    private void EnterDoor()
    {
        if (!playerInside && player != null && currentDoor != null)
        {
            player.position = Vector3.MoveTowards(
                player.position,
                currentDoor.transform.position,
                enterSpeed * Time.deltaTime
            );

            enterTimer += Time.deltaTime;

            if (enterTimer >= enterDuration)
            {
                playerInside = true;
                player.gameObject.SetActive(false);
                currentDoor.GetComponent<Animator>().SetTrigger("Close");
                PlaySound(doorEnter);
            }

            return;
        }

        winDelay -= Time.deltaTime;

        if (winDelay <= 0f)
        {
            gameEnded = true;
            backgroundMusic.Stop();
            ShowPanel(winPanel);
            PlaySound(gameWin);
        }
    }

    // Removes one heart; when no hearts are left the game ends
    public void LoseLife()
    {
        if (gameEnded || hearts.Count == 0)
        {
            return;
        }

        int lastIndex = hearts.Count - 1;

        Heart lastHeart = hearts[lastIndex];

        hearts.RemoveAt(lastIndex);
        Destroy(lastHeart.gameObject);
        PlaySound(laserTouch);

        if (hearts.Count == 0)
        {
            PlaySound(die);
            EndGame();
        }
    }

    // Ends the game: stops the music, hides the player and shows GAME OVER
    private void EndGame()
    {
        EndCombo();
        gameEnded = true;
        backgroundMusic.Stop();

        if (player != null)
        {
            player.gameObject.SetActive(false);
        }

        ShowPanel(gameOverPanel);
    }

    // Shows a UI panel (win or game over)
    private void ShowPanel(GameObject panel)
    {
        if (panel != null)
        {
            panel.SetActive(true);
        }
    }

    // Updates the keys text, for example 3/10
    private void UpdateKeyCounter()
    {
        if (keyCounterText != null)
        {
            keyCounterText.text =
                keys.ToString() + "/" + keysToWin.ToString();
        }
    }

    // Creates the hearts (lives) in the HUD
    private void CreateHearts()
    {
        if (heartPrefab == null || heartsParent == null)
        {
            Debug.LogError("Assign Heart Prefab and Hearts Parent.", this);
            return;
        }

        for (int i = 0; i < startingLives; i++)
        {
            Heart heart = Instantiate(
                heartPrefab,
                heartsParent
            );

            hearts.Add(heart);
        }
    }

    // Restart the current game
    public void RestartGame()
    {
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }

    // Return to the main menu
    public void MainMenu()
    {
        Time.timeScale = 1f;
        MainMenuScript.gameStarted = false;
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }

    // Gives score when landing on a new higher platform and handles the combo
    public void ScorePlatformLanding(Collider2D surface)
    {
        if (gameEnded || !platformNumbers.ContainsKey(surface))
        {
            return;
        }

        int platformNumber = platformNumbers[surface];

        if (platformNumber > highestPlatformReached)
        {
            // How many platforms were skipped in this jump
            int skipped = platformNumber - highestPlatformReached - 1;
            highestPlatformReached = platformNumber;

            // Skipping platforms gives bonus points and continues the combo
            if (skipped > 0)
            {
                int bonus = skipped * skipBonus;
                bonusScore += bonus;
                comboBonus += bonus;
                comboPlatforms += skipped + 1;
                comboTimer = comboTime;
                bonusTextTimer = 0f;
                UpdateComboText();
                PlaySound(comboJump);
            }
            else
            {
                EndCombo();
            }

            UpdateScoreText();
        }
    }

    // Counts down the combo time, shows the bubbles and fills the combo meter
    private void UpdateComboMeter()
    {
        if (bonusTextTimer > 0f)
        {
            bonusTextTimer -= Time.deltaTime;

            if (bonusTextTimer <= 0f)
            {
                UpdateComboText();
            }
        }

        if (comboTimer > 0f)
        {
            comboTimer -= Time.deltaTime;
            starsTimer -= Time.deltaTime;

            if (starsTimer <= 0f)
            {
                ShowComboStars();
                starsTimer = starsInterval;
            }

            if (comboTimer <= 0f)
            {
                EndCombo();
            }
        }

        if (comboMeter != null)
        {
            comboMeter.fillAmount = comboTimer / comboTime;
        }
    }

    // Creates combo bubbles at the player position
    private void ShowComboStars()
    {
        if (comboStarsPrefab == null || player == null)
        {
            return;
        }

        GameObject stars = Instantiate(
            comboStarsPrefab,
            player.position,
            Quaternion.identity
        );

        Destroy(stars, comboStarsTime);
    }

    // Ends the combo and shows the bonus points that were earned
    private void EndCombo()
    {
        comboTimer = 0f;

        if (comboPlatforms > 0)
        {
            comboPlatforms = 0;
            ShowBonusText(comboBonus);
            comboBonus = 0;
        }
        else if (bonusTextTimer <= 0f)
        {
            UpdateComboText();
        }
    }

    // Shows the bonus points (+X) for a short time
    private void ShowBonusText(int bonus)
    {
        if (comboText != null)
        {
            comboText.text = "+" + bonus.ToString();
            bonusTextTimer = bonusTextTime;
        }
    }

    // Shows how many floors are in the current combo
    private void UpdateComboText()
    {
        if (comboText == null)
        {
            return;
        }

        if (comboPlatforms > 0)
        {
            comboText.text = comboPlatforms.ToString() + "\nFLOORS";
        }
        else
        {
            comboText.text = "";
        }
    }

    // Updates the score text: points per platform plus bonus
    private void UpdateScoreText()
    {
        if (scoreText != null)
        {
            scoreText.text = "Score: " + (highestPlatformReached * pointsPerPlatform + bonusScore).ToString();
        }
    }
}