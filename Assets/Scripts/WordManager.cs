using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using TMPro;

public class WordManager : MonoBehaviour
{
    public GameObject zombiePrefab;
    
    public Transform player;
    public Button[] optionButtons;

    private List<WordData> wordPool;
    private List<Zombie> zombies = new List<Zombie>();
    private Zombie activeZombie;

    public float fieldOfView = 90f;  // FOV angle
    public Canvas optionsCanvas;

    [SerializeField] private float verticalFOV = 60f;  // Vertical FOV angle (typically smaller than horizontal)
    [SerializeField] private float maxVerticalAngle = 45f;

    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private float centeringDuration = 0.5f;
    [SerializeField] private FirstPersonLook firstPersonLook;
    
    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip gunSound;

    [Header("Spawn Settings")]
    public Transform[] spawnPoints;  // Array of spawn points
    [SerializeField] private float spawnRadius = 3f; 

    void Start()
    {
        LoadWordData();
        InvokeRepeating(nameof(SpawnZombie), 1f, 2f); // spawn every 2 sec
        optionsCanvas.enabled = false;
    }

    void LoadWordData()
    {
        TextAsset jsonText = Resources.Load<TextAsset>("wordData");
        WordData[] data = JsonHelper.FromJson<WordData>(FixJson(jsonText.text));
        wordPool = new List<WordData>(data);
    }

    void SpawnZombie()
    {
        if (wordPool.Count == 0) return;

        WordData word = wordPool[Random.Range(0, wordPool.Count)];
        GameObject zObj = Instantiate(zombiePrefab, GetRandomSpawnPosition(), Quaternion.identity);
        Zombie zombie = zObj.GetComponent<Zombie>();
        zombie.Setup(word, player);

        zombies.Add(zombie);

        UpdateActiveZombie();
    }

    void UpdateActiveZombie()
    {
        zombies.RemoveAll(z => z == null);
        
        if (zombies.Count == 0)
        {
            HideOptions();
            return;
        }

        Zombie closestInFOV = GetClosestZombieInFOV();

        if (closestInFOV != activeZombie)
        {
            if (activeZombie != null) activeZombie.Deactivate();

            activeZombie = closestInFOV;
            
            if (activeZombie != null)
            {
                activeZombie.Activate();
                ShowOptions();
                SetOptions(activeZombie.myWordData);
            }
            else
            {
                HideOptions();
            }
        }
    }

    private Zombie GetClosestZombieInFOV()
    {
        Zombie closest = null;
        float closestDist = Mathf.Infinity;

        foreach (Zombie z in zombies)
        {
            if (IsInFOV(z.transform.position))
            {
                float dist = Vector3.Distance(z.transform.position, player.position);
                if (dist < closestDist)
                {
                    closest = z;
                    closestDist = dist;
                }
            }
        }

        return closest;
    }

    private bool IsInFOV(Vector3 zombiePosition)
    {
        Vector3 directionToZombie = (zombiePosition - player.position).normalized;
        
        // Horizontal FOV check
        Vector3 horizontalDirection = Vector3.ProjectOnPlane(directionToZombie, Vector3.up).normalized;
        Vector3 horizontalForward = Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
        float horizontalAngle = Vector3.Angle(horizontalForward, horizontalDirection);

        // Vertical FOV check
        float verticalAngle = Vector3.Angle(player.forward, directionToZombie);
        
        // Get the up/down look angle
        float lookAngle = Vector3.Angle(player.forward, horizontalForward);
        if (Vector3.Dot(player.forward, Vector3.up) < 0)
        {
            lookAngle = -lookAngle; // Negative angle when looking down
        }

        bool inHorizontalFOV = horizontalAngle < fieldOfView * 0.5f;
        bool inVerticalFOV = verticalAngle < verticalFOV * 0.5f;
        bool withinLookLimit = Mathf.Abs(lookAngle) < maxVerticalAngle;

        return inHorizontalFOV && inVerticalFOV && withinLookLimit;
    }

    private void ShowOptions()
    {
        if (optionsCanvas != null)
            optionsCanvas.enabled = true;
    }

    private void HideOptions()
    {
        if (optionsCanvas != null)
            optionsCanvas.enabled = false;
    }


    void SetOptions(WordData data)
    {
        List<string> options = new List<string> {
            data.option1, data.option2, data.option3, data.option4
        };

        options = Shuffle(options);

        for (int i = 0; i < optionButtons.Length; i++)
        {
            string choice = options[i];
            optionButtons[i].GetComponentInChildren<TextMeshProUGUI>().text = choice;
            optionButtons[i].onClick.RemoveAllListeners();

            optionButtons[i].onClick.AddListener(() =>
            {
                if (activeZombie != null && choice == activeZombie.myWordData.correctAnswer)
                {
                    zombies.Remove(activeZombie);                   
                    activeZombie.DestroyZombie();
                    activeZombie = null;
                    UpdateActiveZombie(); // select next closest
                }
            });
        }

        for (int i = 0; i < optionButtons.Length; i++)
        {
            string choice = options[i];
            optionButtons[i].GetComponentInChildren<TextMeshProUGUI>().text = choice;
            optionButtons[i].onClick.RemoveAllListeners();

            optionButtons[i].onClick.AddListener(() =>
            {
                if (audioSource != null && gunSound != null)
                {
                    audioSource.PlayOneShot(gunSound);
                }

                if (activeZombie != null && choice == activeZombie.myWordData.correctAnswer)
                {
                    // Store zombie position before destroying
                    Vector3 zombiePos = activeZombie.transform.position;
                    
                    // Center camera on zombie
                    if (cameraFollow != null)
                    {
                        cameraFollow.TemporaryLookAt(zombiePos, centeringDuration);
                    }

                    // Delay zombie destruction
                    activeZombie.RemoveWithScore();
                    StartCoroutine(DestroyZombieAfterCentering(activeZombie));
                }
            });
        }
    }

    Vector3 GetRandomSpawnPosition()
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError("[WordManager] No spawn points assigned!");
            return Vector3.zero;
        }

        Transform selectedSpawn = spawnPoints[Random.Range(0, spawnPoints.Length)];
        
        // Add random offset around the spawn point
        Vector3 randomOffset = new Vector3(
            Random.Range(-spawnRadius, spawnRadius),
            0,
            Random.Range(-spawnRadius, spawnRadius)
        );

        return selectedSpawn.position + randomOffset;
    }

    List<string> Shuffle(List<string> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int rand = Random.Range(i, list.Count);
            (list[i], list[rand]) = (list[rand], list[i]);
        }
        return list;
    }

    string FixJson(string value)
    {
        return "{\"items\":" + value + "}";
    }

    private IEnumerator DestroyZombieAfterCentering(Zombie zombie)
    {
        // Disable player look controls during centering
        if (firstPersonLook != null)
        {
            firstPersonLook.SetLookEnabled(false);
        }

        // Calculate direction to zombie
        Vector3 directionToZombie = (zombie.transform.position - player.position);
        Quaternion targetRotation = Quaternion.LookRotation(directionToZombie);
        
        // Split rotation into horizontal and vertical components
        float targetVerticalAngle = -Mathf.Asin(directionToZombie.normalized.y) * Mathf.Rad2Deg;
        Quaternion targetHorizontalRotation = Quaternion.Euler(0, targetRotation.eulerAngles.y, 0);

        float elapsedTime = 0;
        Quaternion startPlayerRotation = player.rotation;
        float startVerticalAngle = firstPersonLook.GetCurrentVerticalAngle();

        // Smoothly rotate both horizontally and vertically
        while (elapsedTime < centeringDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / centeringDuration;
            
            // Smooth horizontal rotation (player)
            player.rotation = Quaternion.Slerp(startPlayerRotation, targetHorizontalRotation, t);
            
            // Smooth vertical rotation (camera)
            float newVerticalAngle = Mathf.Lerp(startVerticalAngle, targetVerticalAngle - 5f, t);
            firstPersonLook.SetVerticalAngle(newVerticalAngle);
            
            yield return null;
        }

        // Ensure final rotations are exact
        player.rotation = targetHorizontalRotation;
        firstPersonLook.SetVerticalAngle(targetVerticalAngle - 5f);

        yield return new WaitForSeconds(0.2f); // Short pause at center

        // Destroy zombie
        zombies.Remove(zombie);
        zombie.DestroyZombie();
        activeZombie = null;
        
        // Re-enable player look controls
        if (firstPersonLook != null)
        {
            firstPersonLook.SetLookEnabled(true);
        }
        
        UpdateActiveZombie();
    }
}
