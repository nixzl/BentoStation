using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MiniGameStageSelect : MonoBehaviour
{
    [Header("Scene Names")]
    public string mainMenuSceneName = "Main";
    public string stage1SceneName = "MiniGame";
    public string stage2SceneName = "MiniGame_Stage2";
    public string stage3SceneName = "MiniGame_Stage3";

    [Header("Star Display")]
    public Sprite starFullSprite;
    public Sprite starEmptySprite;
    public Image[] stage1Stars;
    public Image[] stage2Stars;
    public Image[] stage3Stars;

    [Header("Audio")]
    public AudioSource bgmSource;
    public AudioSource sfxSource;
    public AudioClip backgroundMusic;
    public AudioClip buttonClickClip;

    private void Start()
    {
        Time.timeScale = 1f;

        ApplyStageStars(1, stage1Stars);
        ApplyStageStars(2, stage2Stars);
        ApplyStageStars(3, stage3Stars);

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
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            BackToMainMenu();
        }
    }

    private void ApplyStageStars(int stageIndex, Image[] starImages)
    {
        if (starImages == null) return;
        int best = MiniGameManager.GetBestStarsForStage(stageIndex);

        for (int i = 0; i < starImages.Length; i++)
        {
            Image img = starImages[i];
            if (img == null) continue;

            bool earned = i < best;
            if (starFullSprite != null && starEmptySprite != null)
            {
                img.sprite = earned ? starFullSprite : starEmptySprite;
                img.color = Color.white;
            }
            else
            {
                img.color = earned ? new Color(1f, 0.82f, 0.15f) : new Color(0.35f, 0.35f, 0.4f);
            }
        }
    }

    public void LoadStage1() => LoadScene(stage1SceneName);
    public void LoadStage2() => LoadScene(stage2SceneName);
    public void LoadStage3() => LoadScene(stage3SceneName);
    public void BackToMainMenu() => LoadScene(mainMenuSceneName);

    private void LoadScene(string sceneName)
    {
        if (sfxSource != null && buttonClickClip != null)
        {
            sfxSource.PlayOneShot(buttonClickClip);
        }
        Time.timeScale = 1f;
        if (!string.IsNullOrEmpty(sceneName))
        {
            SceneManager.LoadScene(sceneName);
        }
    }
}
