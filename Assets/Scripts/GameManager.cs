using UnityEngine;
using TMPro;
using System;
using UnityEngine.UI;
using UnityEngine.SceneManagement;


public class GameManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI highScoreText;
    [SerializeField] private Canvas optionsCanvas;
    [SerializeField] private Canvas gameOver;
    [SerializeField] private TextMeshProUGUI gameScoreText;
    [SerializeField] private TextMeshProUGUI gameHighScoreText;
    [SerializeField] private TextMeshProUGUI gameOverText;
    [SerializeField] private Canvas onScreenElements;
    [SerializeField] private Button nextLevelButton;

    [Header("Game Settings")]
    [SerializeField] private float gameTime = 150f; // 2 minutes 30 seconds
    public int scorePerKill = 100;

    private float currentTime;
    private int currentScore = 0;
    private string currentLevel;
    private bool gameWon = false;
    private bool isGamePaused = false;

    private void Start()
    {
        currentTime = gameTime;
        currentLevel = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        gameOver.gameObject.SetActive(false);
        onScreenElements.gameObject.SetActive(true);
        LoadHighScore();
        UpdateUI();
    }

    private void Update()
    {
        if (!isGamePaused)
        {
            currentTime -= Time.deltaTime;
            UpdateUI();

            if (currentTime <= 0)
            {
                gameWon = true;
                GameOver();
                CheckHighScore();
            }
        }
    }

    private void UpdateUI()
    {
        TimeSpan time = TimeSpan.FromSeconds(currentTime);
        timerText.text = $"{time.Minutes:D2}:{time.Seconds:D2}";
        scoreText.text = $"Score: {currentScore}";
        highScoreText.text = $"High Score: {PlayerPrefs.GetInt(currentLevel + "_HighScore", 0)}";
    }

    public void AddScore()
    {
        Debug.Log("Score Added");
        currentScore += scorePerKill;
        UpdateUI();
    }

    public void GameOver()
    {
        isGamePaused = true;
        Time.timeScale = 0f;
        optionsCanvas.gameObject.SetActive(false);
        gameOver.gameObject.SetActive(true);
        gameScoreText.text = $"Score: {currentScore}";
        CheckHighScore();
        gameHighScoreText.text = $"High Score: {PlayerPrefs.GetInt(currentLevel + "_HighScore", 0)}";
        gameOverText.text = gameWon ? "You Survived!" : "You Got Eatten!";
        gameOverText.color = gameWon ? Color.green : Color.red;
        onScreenElements.gameObject.SetActive(false);
        if (gameWon)
        {
            bool isDailyChallenge = PlayerPrefs.GetInt("IsDailyChallenge", 0) == 1;
            if (!isDailyChallenge)
            {
                // Normal level completion logic
                string currentLevel = SceneManager.GetActiveScene().name;
                int levelNumber = int.Parse(currentLevel.Replace("Level_", ""));
                PlayerPrefs.SetInt($"Level_{levelNumber + 1}_Unlocked", 1);
                nextLevelButton.gameObject.SetActive(true);
            }
            else
            {
                // Daily challenge completion
                nextLevelButton.gameObject.SetActive(false);
                PlayerPrefs.DeleteKey("IsDailyChallenge");
            }
            PlayerPrefs.Save();
        }

        if (nextLevelButton != null)
        {
            nextLevelButton.gameObject.SetActive(gameWon);
        }

        Zombie[] allZombies = FindObjectsOfType<Zombie>();
        foreach (Zombie zombie in allZombies)
        {
            AudioSource zombieAudio = zombie.GetComponent<AudioSource>();
            if (zombieAudio != null)
            {
                zombieAudio.Stop();
            }
        }
    }

    private void CheckHighScore()
    {
        int highScore = PlayerPrefs.GetInt(currentLevel + "_HighScore", 0);
        if (currentScore > highScore)
        {
            PlayerPrefs.SetInt(currentLevel + "_HighScore", currentScore);
            PlayerPrefs.Save();
            LoadHighScore();
        }
    }

    private void LoadHighScore()
    {
        int highScore = PlayerPrefs.GetInt(currentLevel + "_HighScore", 0);
        highScoreText.text = $"High Score: {highScore}";
    }

    public void LoadNextLevel()
    {
        Time.timeScale = 1f;
        int nextSceneIndex = SceneManager.GetActiveScene().buildIndex + 1;
        
        if (nextSceneIndex < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(nextSceneIndex);
        }
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(0);
        }
    }

    public void ReloadCurrentLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void MainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(0);
    }

    
}