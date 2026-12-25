using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MiniGameManager : MonoBehaviour
{
    public enum GameState
    {
        Playing,
        Paused,
        Won,
        Lost
    }

    public const string BestStarsPrefKey = "MiniGame_BestStars";
    public static MiniGameManager Instance { get; private set; }

    [Header("Scene Navigation")]
    public string mainMenuSceneName = "Main";

    [Header("Stage Timer & Star Rules")]
    [Tooltip("Countdown timer in seconds for reaching the customer.")]
    public float stageTimeLimit = 60f;
    [Tooltip("Minimum seconds remaining required for the Time Star (0 = beating the stage timer grants it).")]
    public float bonusTimeRemaining = 0f;

    [Header("References")]
    public Player_Mov player;
    public PlayerHealth playerHealth;
    public ChaseCustomerNPC customer;
    public Transform stageStartMarker;
    public Transform stageGoalMarker;

    [Header("HUD UI")]
    public Text timerText;
    public Text statusHintText;
    public Image[] heartImages;
    public Sprite heartFullSprite;
    public Sprite heartEmptySprite;
    public Slider progressSlider;

    [Header("Pause UI")]
    public GameObject pausePanel;
    public Slider bgmSlider;
    public Slider sfxSlider;

    [Header("Result UI")]
    public GameObject resultPanel;
    public Text resultTitleText;
    public Text resultDetailsText;
    public Text bestStarsText;
    public Image[] resultStarImages;
    public Sprite starFullSprite;
    public Sprite starEmptySprite;

    [Header("Audio")]
    public AudioSource bgmSource;
    public AudioSource sfxSource;
    public AudioClip backgroundMusic;
    public AudioClip buttonClickClip;
    public AudioClip winClip;

    private GameState currentState = GameState.Playing;
    private float timeRemaining;
    private int lastEarnedStars = 0;
    private float starAnimTimer = 0f;
    private bool animateStars = false;
    private float startX;
    private float goalX;
    private float hintTimer = 3.2f;

    private AudioClip jumpClip;
    private AudioClip stompClip;
    private AudioClip hurtClip;
    private AudioClip loseClip;
    private AudioClip starClip;
    private int starsPoppedSoundCount = 0;

    public bool IsPlaying => currentState == GameState.Playing;
    public float TimeRemaining => timeRemaining;
    public int LastEarnedStars => lastEarnedStars;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;

        BuildProceduralSFX();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        Time.timeScale = 1f;
        timeRemaining = stageTimeLimit;

        if (player == null) player = FindFirstObjectByType<Player_Mov>();
        if (playerHealth == null) playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (customer == null) customer = FindFirstObjectByType<ChaseCustomerNPC>();

        if (playerHealth != null)
        {
            playerHealth.OnHeartsChanged += UpdateHeartsUI;
            UpdateHeartsUI(playerHealth.CurrentHearts, playerHealth.MaxHearts);
        }

        startX = stageStartMarker != null
            ? stageStartMarker.position.x
            : (player != null ? player.transform.position.x : 0f);
        goalX = stageGoalMarker != null
            ? stageGoalMarker.position.x
            : (customer != null ? customer.goalStopX : startX + 50f);

        if (pausePanel != null) pausePanel.SetActive(false);
        if (resultPanel != null) resultPanel.SetActive(false);
        if (statusHintText != null) statusHintText.gameObject.SetActive(true);

        SetupAudio();
        UpdateTimerUI();
        UpdateProgressUI();
    }

    private void SetupAudio()
    {
        float savedBGM = PlayerPrefs.GetFloat("BGMVolume", 1f);
        float savedSFX = PlayerPrefs.GetFloat("SFXVolume", 1f);

        if (bgmSource != null)
        {
            if (backgroundMusic != null && bgmSource.clip == null)
            {
                bgmSource.clip = backgroundMusic;
            }
            bgmSource.loop = true;
            bgmSource.volume = savedBGM;
            if (bgmSource.clip != null && !bgmSource.isPlaying)
            {
                bgmSource.Play();
            }
        }

        if (sfxSource != null)
        {
            sfxSource.volume = savedSFX;
        }

        if (bgmSlider != null)
        {
            bgmSlider.value = savedBGM;
            bgmSlider.onValueChanged.AddListener(SetBGMVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.value = savedSFX;
            sfxSlider.onValueChanged.AddListener(SetSFXVolume);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (currentState == GameState.Playing) OpenPause();
            else if (currentState == GameState.Paused) ClosePause();
        }

        if (animateStars)
        {
            UpdateStarPopAnimation();
        }

        if (currentState != GameState.Playing) return;

        if (hintTimer > 0f)
        {
            hintTimer -= Time.deltaTime;
            if (hintTimer <= 0f && statusHintText != null)
            {
                statusHintText.gameObject.SetActive(false);
            }
        }

        timeRemaining = Mathf.Max(0f, timeRemaining - Time.deltaTime);
        UpdateTimerUI();
        UpdateProgressUI();

        if (timeRemaining <= 0f)
        {
            LoseStage("Time's Up!");
        }
    }

    private void UpdateTimerUI()
    {
        if (timerText == null) return;

        int minutes = Mathf.FloorToInt(timeRemaining / 60f);
        int seconds = Mathf.FloorToInt(timeRemaining % 60f);
        timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);

        if (timeRemaining <= 10f && currentState == GameState.Playing)
        {
            float pulse = 0.7f + 0.3f * Mathf.Abs(Mathf.Sin(Time.time * 6f));
            timerText.color = new Color(1f, 0.25f * pulse, 0.25f * pulse, 1f);
        }
        else
        {
            timerText.color = Color.white;
        }
    }

    private void UpdateProgressUI()
    {
        if (progressSlider == null || player == null) return;

        float denom = Mathf.Max(0.1f, goalX - startX);
        progressSlider.value = Mathf.Clamp01((player.transform.position.x - startX) / denom);
    }

    private void UpdateHeartsUI(int current, int max)
    {
        if (heartImages == null) return;

        for (int i = 0; i < heartImages.Length; i++)
        {
            Image img = heartImages[i];
            if (img == null) continue;

            bool filled = i < current;
            if (heartFullSprite != null && heartEmptySprite != null)
            {
                img.sprite = filled ? heartFullSprite : heartEmptySprite;
                img.color = Color.white;
            }
            else
            {
                img.color = filled ? new Color(0.95f, 0.25f, 0.3f) : new Color(0.3f, 0.3f, 0.35f, 0.6f);
            }
        }
    }

    public int CalculateStars(int heartsLeft, float remainingTime, out bool beatTime, out bool healthyHearts)
    {
        // Star 1: Returned the customer's belonging
        int stars = 1;

        // Star 2: Beat the stage timer (or optional par time threshold)
        beatTime = remainingTime >= bonusTimeRemaining;
        if (beatTime)
        {
            stars++;
        }

        // Star 3: Kept more than 1 heart (if player is down to 1 heart, stars -1)
        healthyHearts = heartsLeft > 1;
        if (healthyHearts)
        {
            stars++;
        }

        return Mathf.Clamp(stars, 1, 3);
    }

    public void WinStage()
    {
        if (currentState != GameState.Playing && currentState != GameState.Paused) return;
        currentState = GameState.Won;

        int heartsLeft = playerHealth != null ? playerHealth.CurrentHearts : 3;
        bool beatTime;
        bool healthyHearts;
        lastEarnedStars = CalculateStars(heartsLeft, timeRemaining, out beatTime, out healthyHearts);

        int previousBest = PlayerPrefs.GetInt(BestStarsPrefKey, 0);
        int bestStars = Mathf.Max(previousBest, lastEarnedStars);
        if (bestStars > previousBest)
        {
            PlayerPrefs.SetInt(BestStarsPrefKey, bestStars);
            PlayerPrefs.Save();
        }

        if (player != null)
        {
            player.SetControlsEnabled(false);
        }

        if (winClip != null)
        {
            PlaySFX(winClip);
        }

        int minutes = Mathf.FloorToInt(timeRemaining / 60f);
        int seconds = Mathf.FloorToInt(timeRemaining % 60f);
        string details =
            "+ Returned Belonging\n" +
            (beatTime
                ? string.Format("+ Beat Timer ({0:00}:{1:00} left)\n", minutes, seconds)
                : string.Format("- Target Time Missed ({0:00}:{1:00} left)\n", minutes, seconds)) +
            (healthyHearts
                ? string.Format("+ Hearts Left: {0}/3", heartsLeft)
                : "- Only 1 Heart Left (-1 Star)");

        ShowResultPanel("Belonging Returned!", details, bestStars, lastEarnedStars);
    }

    public void LoseStage(string reason)
    {
        if (currentState == GameState.Won || currentState == GameState.Lost) return;
        currentState = GameState.Lost;
        lastEarnedStars = 0;

        if (player != null)
        {
            player.SetControlsEnabled(false);
        }

        if (loseClip != null)
        {
            PlaySFX(loseClip);
        }

        int heartsLeft = playerHealth != null ? playerHealth.CurrentHearts : 0;
        int bestStars = PlayerPrefs.GetInt(BestStarsPrefKey, 0);
        string details =
            reason + "\n" +
            string.Format("Hearts Left: {0}/3\n", heartsLeft) +
            "Return the phone before time runs out!";

        ShowResultPanel(reason, details, bestStars, 0);
    }

    private void ShowResultPanel(string title, string details, int bestStars, int earnedStars)
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (statusHintText != null) statusHintText.gameObject.SetActive(false);

        Time.timeScale = 0f;

        if (resultPanel != null) resultPanel.SetActive(true);
        if (resultTitleText != null) resultTitleText.text = title;
        if (resultDetailsText != null) resultDetailsText.text = details;
        if (bestStarsText != null) bestStarsText.text = "Best: " + bestStars + " / 3 Stars";

        if (resultStarImages != null)
        {
            for (int i = 0; i < resultStarImages.Length; i++)
            {
                Image img = resultStarImages[i];
                if (img == null) continue;

                img.sprite = (i < earnedStars && starFullSprite != null) ? starFullSprite : starEmptySprite;
                img.color = (starFullSprite != null && starEmptySprite != null)
                    ? Color.white
                    : (i < earnedStars ? new Color(1f, 0.82f, 0.15f) : new Color(0.35f, 0.35f, 0.4f));
                img.transform.localScale = i < earnedStars ? Vector3.zero : Vector3.one;
            }
        }

        starAnimTimer = 0f;
        starsPoppedSoundCount = 0;
        animateStars = earnedStars > 0;
    }

    private void UpdateStarPopAnimation()
    {
        if (resultStarImages == null)
        {
            animateStars = false;
            return;
        }

        starAnimTimer += Time.unscaledDeltaTime;
        bool allDone = true;

        for (int i = 0; i < lastEarnedStars && i < resultStarImages.Length; i++)
        {
            Image img = resultStarImages[i];
            if (img == null) continue;

            float delay = i * 0.28f;
            float t = Mathf.Clamp01((starAnimTimer - delay) / 0.28f);

            if (t > 0f && starsPoppedSoundCount == i)
            {
                starsPoppedSoundCount++;
                PlaySFX(starClip);
            }

            // Ease-out overshoot pop
            float scale = t <= 0f ? 0f : (1f + Mathf.Sin(t * Mathf.PI) * 0.25f) * t;
            if (t >= 1f) scale = 1f;
            else allDone = false;

            img.transform.localScale = new Vector3(scale, scale, 1f);
        }

        if (allDone)
        {
            animateStars = false;
        }
    }

    public void TogglePause()
    {
        if (currentState == GameState.Playing) OpenPause();
        else if (currentState == GameState.Paused) ClosePause();
    }

    public void OpenPause()
    {
        if (currentState != GameState.Playing) return;
        currentState = GameState.Paused;
        Time.timeScale = 0f;
        if (pausePanel != null) pausePanel.SetActive(true);
        PlayButtonSFX();
    }

    public void ClosePause()
    {
        if (currentState != GameState.Paused) return;
        currentState = GameState.Playing;
        Time.timeScale = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);
        PlayButtonSFX();
    }

    public void RetryStage()
    {
        PlayButtonSFX();
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMainMenu()
    {
        PlayButtonSFX();
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void SetBGMVolume(float volume)
    {
        PlayerPrefs.SetFloat("BGMVolume", volume);
        if (bgmSource != null)
        {
            bgmSource.volume = volume;
        }
    }

    public void SetSFXVolume(float volume)
    {
        PlayerPrefs.SetFloat("SFXVolume", volume);
        if (sfxSource != null)
        {
            sfxSource.volume = volume;
        }
    }

    public void PlayButtonSFX() => PlaySFX(buttonClickClip);
    public void PlayJumpSFX() => PlaySFX(jumpClip);
    public void PlayStompSFX() => PlaySFX(stompClip);
    public void PlayHurtSFX() => PlaySFX(hurtClip);

    private void PlaySFX(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    private void BuildProceduralSFX()
    {
        jumpClip = CreateSweepClip("JumpSFX", 260f, 560f, 0.12f, 0.22f);
        stompClip = CreateSweepClip("StompSFX", 380f, 120f, 0.14f, 0.30f);
        hurtClip = CreateSweepClip("HurtSFX", 220f, 75f, 0.24f, 0.32f);
        loseClip = CreateSweepClip("LoseSFX", 300f, 110f, 0.45f, 0.26f);
        starClip = CreateSweepClip("StarSFX", 620f, 940f, 0.15f, 0.22f);
    }

    private static AudioClip CreateSweepClip(string clipName, float startFreq, float endFreq, float duration, float amplitude)
    {
        const int sampleRate = 22050;
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
        float[] samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            float envelope = (1f - t) * (1f - t);
            phase += 2f * Mathf.PI * freq / sampleRate;
            samples[i] = Mathf.Sin(phase) * amplitude * envelope;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
