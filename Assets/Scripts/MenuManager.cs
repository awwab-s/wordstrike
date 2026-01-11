using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;

public class MenuManager : MonoBehaviour
{
    [System.Serializable]
    public class LevelButton
    {
        public Button button;
        //public TextMeshProUGUI levelText;
        public Image lockIcon;
    }

    [Header("Level Buttons")]
    [SerializeField] private LevelButton[] levelButtons;

    [Header("Menu Screens")]
    [SerializeField] private GameObject loadingScreen;
    [SerializeField] private GameObject mainMenu;

    [Header("Slider")]
    [SerializeField] private Slider loadingSlider;

    [Header("Daily Challenge")]
    [SerializeField] private Button dailyChallengeButton;
    [SerializeField] private Image dailyChallengeLockIcon;
    private const string LAST_CHALLENGE_DATE_KEY = "LastDailyChallengeDate";
    private const string DAILY_CHALLENGE_MODE_KEY = "IsDailyChallenge";
    
    private void Awake()
    {
        Debug.Log("[MenuManager] Awake called");
    }
    
    private void Start()
    {
        Debug.Log("[MenuManager] Start called");
        InitializeLevelButtons();
        CheckDailyChallenge();
        
        if (dailyChallengeButton != null)
        {
            dailyChallengeButton.onClick.RemoveAllListeners();
            dailyChallengeButton.onClick.AddListener(StartDailyChallenge);
        }
    }

    private void InitializeLevelButtons()
    {
        Debug.Log("[MenuManager] Starting button initialization...");

        if (levelButtons == null || levelButtons.Length == 0)
        {
            Debug.LogError("[MenuManager] Level buttons array is null or empty!");
            return;
        }

        // First level is always unlocked
        PlayerPrefs.SetInt("Level_1_Unlocked", 1);
        Debug.Log("[MenuManager] Level 1 unlocked status: " + PlayerPrefs.GetInt("Level_1_Unlocked"));

        for (int i = 0; i < levelButtons.Length; i++)
        {
            if (levelButtons[i] == null)
            {
                Debug.LogError($"[MenuManager] LevelButton {i} is null!");
                continue;
            }

            if (levelButtons[i].button == null)
            {
                Debug.LogError($"[MenuManager] Button {i} reference is null!");
                continue;
            }

            if (levelButtons[i].lockIcon == null)
            {
                Debug.LogError($"[MenuManager] Lock icon {i} reference is null!");
                continue;
            }

            int levelIndex = i + 1;
            bool isUnlocked = PlayerPrefs.GetInt($"Level_{levelIndex}_Unlocked", 0) == 1;
            
            Debug.Log($"[MenuManager] Setting up level {levelIndex}, Unlocked: {isUnlocked}");
            
            // Set button interactable state
            levelButtons[i].button.interactable = isUnlocked;
            levelButtons[i].lockIcon.enabled = !isUnlocked;

            // Setup click handler
            int capturedIndex = levelIndex;
            levelButtons[i].button.onClick.RemoveAllListeners();
            levelButtons[i].button.onClick.AddListener(() => LoadLevel(capturedIndex));
        }
    }

    private void OnEnable()
    {
        // Verify button setup when object is enabled
        foreach (var levelButton in levelButtons)
        {
            if (levelButton.button != null)
            {
                Debug.Log($"Button has {levelButton.button.onClick.GetPersistentEventCount()} listeners");
            }
        }
    }

    private void LoadLevel(int levelIndex)
    {
        SceneManager.LoadScene($"Level_{levelIndex}");
    }

    // Call this method when a level is completed to unlock the next level
    public void UnlockNextLevel(int currentLevel)
    {   
        Debug.Log($"[MenuManager] Unlocking next level for current level: {currentLevel}");
        if (currentLevel < levelButtons.Length)
        {
            PlayerPrefs.SetInt($"Level_{currentLevel + 1}_Unlocked", 1);
            PlayerPrefs.Save();
        }
    }

    public void LoadLevelBtn(int levelIndex)
    {
        if (levelIndex < 1 || levelIndex > levelButtons.Length)
        {
            Debug.LogError($"[MenuManager] Invalid level index: {levelIndex}");
            return;
        }

        loadingScreen.SetActive(true);
        mainMenu.SetActive(false);
        
        StartCoroutine(LoadLevelAsync(levelIndex));
    }

    private IEnumerator LoadLevelAsync(int levelIndex)
    {
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync($"Level_{levelIndex}");
        //asyncLoad.allowSceneActivation = false;

        while (!asyncLoad.isDone)
        {
            loadingSlider.value = asyncLoad.progress;
            if (asyncLoad.progress >= 0.9f)
            {
                loadingSlider.value = 1f;
                asyncLoad.allowSceneActivation = true;
            }
            yield return null;
        }
    }

    private void CheckDailyChallenge()
    {
        string lastPlayedDate = PlayerPrefs.GetString(LAST_CHALLENGE_DATE_KEY, "");
        string currentDate = System.DateTime.Now.ToString("yyyy-MM-dd");
        
        bool canPlay = lastPlayedDate != currentDate;
        
        if (dailyChallengeButton != null)
        {
            dailyChallengeButton.interactable = canPlay;
        }
        if (dailyChallengeLockIcon != null)
        {
            dailyChallengeLockIcon.enabled = !canPlay;
        }
        
        Debug.Log($"[MenuManager] Daily Challenge available: {canPlay}");
    }

    public void StartDailyChallenge()
    {
        // Save current date
        string currentDate = System.DateTime.Now.ToString("yyyy-MM-dd");
        PlayerPrefs.SetString(LAST_CHALLENGE_DATE_KEY, currentDate);
        
        // Set daily challenge mode
        PlayerPrefs.SetInt(DAILY_CHALLENGE_MODE_KEY, 1);
        PlayerPrefs.Save();
        
        // Load random level
        int randomLevel = UnityEngine.Random.Range(1, levelButtons.Length + 1);
        Debug.Log($"[MenuManager] Starting Daily Challenge with Level_{randomLevel}");
        
        loadingScreen.SetActive(true);
        mainMenu.SetActive(false);
        StartCoroutine(LoadLevelAsync(randomLevel));
    }

    public void ResetAllData()
    {
        Debug.Log("Resetting all game data...");
        
        // Reset high scores for all levels
        for (int i = 1; i <= 10; i++)
        {
            PlayerPrefs.DeleteKey($"Level_{i}_HighScore");
            PlayerPrefs.DeleteKey($"Level_{i}_Unlocked");
        }

        // Reset daily challenge data
        PlayerPrefs.DeleteKey(LAST_CHALLENGE_DATE_KEY);
        PlayerPrefs.DeleteKey(DAILY_CHALLENGE_MODE_KEY);

        // Ensure level 1 is unlocked
        PlayerPrefs.SetInt("Level_1_Unlocked", 1);
        
        // Save changes
        PlayerPrefs.Save();

        // Reload the scene to apply changes
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        
        Debug.Log("All game data has been reset");
    }
}