
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class FinalLvl_SM : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private List<MosquitoSpawner> mosquitoSpawners = new();
    [SerializeField] private MosquitoManager mosquitoManager;

    [Header("Wave Settings")]
    [SerializeField] private List<int> numMosquitos = new();
    [SerializeField] private float timeBetweenWaves = 10f;
    [SerializeField] private float spawnRetryInterval = 1f;

    [Header("UI")]
    [SerializeField] private PlayerHUDController playerHUD;
    [SerializeField] private PauseMenuController pauseCanvas;

    private enum WaveState
    {
        Spawning,
        Active,
        Countdown,
        Finished,
        Failed,
        Preparation
    }

    private WaveState currentState;
    private int currentWave;
    private int spawnedThisWave;
    private float countdown;
    private float spawnRetryTimer;

    private void Start()
    {
        playerHUD.ShowCountdown(false);

        if (numMosquitos.Count == 0)
        {
            FinishLevel();
            return;
        }

        playerHUD.SetWave(1, numMosquitos.Count);
        StartPreparation();
    }

    private void Update()
    {
        switch (currentState)
        {
            case WaveState.Spawning:
                // Retry if a spawn location was unavailable.
                spawnRetryTimer -= Time.deltaTime;

                if (spawnRetryTimer <= 0f)
                    SpawnRemainingMosquitoes();
                break;

            case WaveState.Active:
                CheckWaveCompletion();
                break;

            case WaveState.Preparation:
                UpdatePreparation();
                break;

            case WaveState.Countdown:
                UpdateCountdown();
                break;

            case WaveState.Finished:
                break;

            case WaveState.Failed:
                break;
        }
    }

    private void StartWave()
    {
        currentState = WaveState.Spawning;
        spawnedThisWave = 0;
        spawnRetryTimer = 0f;

        playerHUD.ShowCountdown(false);
        playerHUD.SetWave(currentWave + 1, numMosquitos.Count);

        SpawnRemainingMosquitoes();
    }

    private void SpawnRemainingMosquitoes()
    {
        if (currentWave < 0 || currentWave >= numMosquitos.Count)
        {
            FinishLevel();
            return;
        }

        int required = Mathf.Max(0, numMosquitos[currentWave]);

        if (mosquitoSpawners == null || mosquitoSpawners.Count == 0)
        {
            Debug.LogWarning("No mosquito spawners assigned.", this);
            return;
        }

        while (spawnedThisWave < required)
        {
            // Rotate through spawners instead of always starting at the first.
            int spawnerIndex = spawnedThisWave % mosquitoSpawners.Count;
            MosquitoSpawner spawner = mosquitoSpawners[spawnerIndex];

            if (spawner == null)
            {
                spawnRetryTimer = spawnRetryInterval;
                return;
            }

            MosquitoAgent mosquito = spawner.SpawnMosquito();

            if (mosquito == null)
            {
                // Retry spawning later if this spawner cannot find a location.
                spawnRetryTimer = spawnRetryInterval;
                return;
            }

            spawnedThisWave++;
        }

        currentState = WaveState.Active;
    }

    private void CheckWaveCompletion()
    {
        // All mosquitoes have been returned to the pool.
        if (mosquitoManager.ActiveMosquitoCount > 0)
            return;

        if (currentWave >= numMosquitos.Count - 1)
        {
            FinishLevel();
            return;
        }

        StartCountdown();
    }

    private void StartCountdown()
    {
        currentState = WaveState.Countdown;
        countdown = timeBetweenWaves;

        playerHUD.SetCountdownLabel("NEXT WAVE IN");
        playerHUD.SetReadyMode(false);
        playerHUD.SetCountdown(countdown);
        playerHUD.ShowCountdown(true);
    }

    private void UpdateCountdown()
    {
        countdown -= Time.deltaTime;
        countdown = Mathf.Max(0f, countdown);

        UpdateCountdownDisplay();

        if (countdown <= 0f)
        {
            currentWave++;
            StartWave();
        }
    }

    private void UpdateCountdownDisplay()
    {
        playerHUD.SetCountdown(countdown);
    }

    private void FinishLevel()
    {
        if (currentState == WaveState.Failed ||
            currentState == WaveState.Finished)
            return;

        currentState = WaveState.Finished;

        pauseCanvas.ShowWaveComplete();
    }

    private void StartPreparation()
    {
        currentState = WaveState.Preparation;

        playerHUD.SetCountdownLabel("FIRST WAVE");
        playerHUD.SetReadyMode(true);
        playerHUD.ShowCountdown(true);
    }

    private void UpdatePreparation()
    {
        if (Time.timeScale == 0f)
            return;

        if (Keyboard.current != null &&
            Keyboard.current.gKey.wasPressedThisFrame)
        {
            StartWave();
        }
    }

    public void FailLevel()
    {
        if (currentState == WaveState.Failed ||
            currentState == WaveState.Finished)
            return;

        currentState = WaveState.Failed;
        
        pauseCanvas.ShowGameOver();
    }

    // Connect this method to the Reset button's OnClick event.
    public void ResetLevel()
    {
        Time.timeScale = 1f;

        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.buildIndex);
    }
}
