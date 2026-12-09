using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.WorldMap;

/// <summary>
/// Controls enemy spawning for a 2D Tower Defense game.
/// Handles map-specific wave configurations, sequential enemy spawning,
/// and pauses at the end of each wave until prompted to continue.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    public enum SpawnerState
    {
        Idle,               // Waiting to start the first wave
        Spawning,           // Currently spawning enemies for the active wave
        WaitingForNextWave, // Wave spawning finished; paused until prompted to continue
        Completed           // All waves for the active map are finished
    }

    [Header("Spawn Position")]
    [Tooltip("Default 2D spawn location. If null, this GameObject's transform is used.")]
    [SerializeField] private Transform defaultSpawnPoint = null;

    [Tooltip("Optional parent transform to organize spawned enemies in the Hierarchy.")]
    [SerializeField] private Transform enemyContainer = null;

    [Header("Map Configuration")]
    [Tooltip("ID or name of the map currently active (e.g., 'Level1', 'Grasslands').")]
    [SerializeField] private string activeMapId = "Map_01";

    [Tooltip("If true, automatically sets activeMapId to the active Scene name upon start.")]
    [SerializeField] private bool autoDetectMapFromScene = false;

    [Tooltip("Direct override asset for this map's waves. If assigned, this takes top priority.")]
    [SerializeField] private MapWaveDataSO activeMapConfigOverride = null;

    [Tooltip("List of ScriptableObject wave configurations for different maps.")]
    [SerializeField] private List<MapWaveDataSO> scriptableMapConfigs = new List<MapWaveDataSO>();

    [Tooltip("Inline wave configurations defined directly in this component's inspector.")]
    [SerializeField] private List<MapWaveData> inlineMapConfigs = new List<MapWaveData>();

    [Header("Wave Progression Settings")]
    [Tooltip("If true, Wave 1 starts automatically when the scene loads. If false, waits for StartNextWave() prompt.")]
    [SerializeField] private bool autoStartFirstWave = false;

    [Tooltip("If true, requires all living enemies of the current wave to be defeated before StartNextWave() can be triggered.")]
    [SerializeField] private bool requireEnemiesClearedBeforeNextWave = true;

    [Header("Debug")]
    [Tooltip("If true, logs each wave starting and finishing and map changes to the Console. Warnings are always logged.")]
    [SerializeField] private bool logProgress = false;

    [Header("Events")]
    [Tooltip("Invoked whenever an enemy is instantiated.")]
    public UnityEvent<GameObject> onEnemySpawned = new UnityEvent<GameObject>();

    [Tooltip("Invoked when a wave starts spawning. Passes (currentWaveNumber, totalWaves).")]
    public UnityEvent<int, int> onWaveStarted = new UnityEvent<int, int>();

    [Tooltip("Invoked when all enemies in the current wave have finished spawning. Passes (completedWaveNumber).")]
    public UnityEvent<int> onWaveCompleted = new UnityEvent<int>();

    [Tooltip("Invoked when all enemies in the current wave have finished spawning and no living enemies remain. Passes (clearedWaveNumber).")]
    public UnityEvent<int> onWaveCleared = new UnityEvent<int>();

    [Tooltip("Invoked when all waves for the active map have been finished.")]
    public UnityEvent onAllWavesCompleted = new UnityEvent();

    [Tooltip("Invoked when the active map changes. Passes (mapId).")]
    public UnityEvent<string> onMapChanged = new UnityEvent<string>();

    // Runtime state
    private SpawnerState currentState = SpawnerState.Idle;
    private int currentWaveIndex = 0;
    private int activeWaveNumber = 0;
    private bool allEntriesSpawnedForActiveWave = false;
    private bool waveClearPending = false;
    private List<Wave> activeWaves = new List<Wave>();
    private Coroutine spawnCoroutine;
    // The one tally of living enemies. Only SetLiving writes it; LivingEnemyCount, WaitingForClear
    // and the wave-clear check all read it. Enemies this spawner sends, centipede children, summons
    // and every enemy that joins the EnemyRegistry (husks, enemies placed by hand) are in it.
    private readonly HashSet<GameObject> activeLivingEnemies = new HashSet<GameObject>();

    // Public Getters
    public SpawnerState CurrentState { get { return currentState; } }
    public string ActiveMapId { get { return activeMapId; } }
    public int CurrentWaveIndex { get { return currentWaveIndex; } }
    public int CurrentWaveNumber { get { return currentWaveIndex + 1; } }
    public int TotalWaves { get { return activeWaves != null ? activeWaves.Count : 0; } }

    /// <summary>
    /// Current count of alive enemies on the map: the size of the one tally (see SetLiving).
    /// Goes up when this spawner spawns an enemy, when enemies make other enemies (Centipede splitting,
    /// summons, husks) and when any enemy joins the EnemyRegistry; goes down when an enemy dies, reaches
    /// the destination, is disabled or is destroyed.
    /// </summary>
    public int LivingEnemyCount { get { PruneGoneEnemies(); return activeLivingEnemies.Count; } }
    public bool IsSpawning { get { return currentState == SpawnerState.Spawning; } }

    /// <summary>
    /// True while this map holds the next wave back until every living enemy is gone
    /// (<c>requireEnemiesClearedBeforeNextWave</c>) and some are still alive. StartNextWave refuses then.
    /// </summary>
    public bool WaitingForClear { get { return requireEnemiesClearedBeforeNextWave && LivingEnemyCount > 0; } }

    /// <summary>
    /// Returns the wave at the zero-based index, or null if out of range.
    /// </summary>
    public Wave GetWave(int waveIndex)
    {
        if (activeWaves == null || waveIndex < 0 || waveIndex >= activeWaves.Count)
        {
            return null;
        }

        return activeWaves[waveIndex];
    }

    /// <summary>
    /// Returns the displayable description for the wave following <paramref name="completedWaveNumber"/>,
    /// or null if there is no next wave or its description is blank or default.
    /// </summary>
    public string GetUpcomingWaveDescription(int completedWaveNumber)
    {
        if (completedWaveNumber < 1)
        {
            return null;
        }

        // completedWaveNumber is 1-based (waveIdx + 1), which equals the 0-based index of the next wave.
        Wave nextWave = GetWave(completedWaveNumber);
        return GetDisplayableWaveDescription(nextWave);
    }

    /// <summary>
    /// Returns a trimmed description if <paramref name="wave"/> has non-blank, non-default text; otherwise null.
    /// </summary>
    public static string GetDisplayableWaveDescription(Wave wave)
    {
        if (wave == null || string.IsNullOrWhiteSpace(wave.waveDescription))
        {
            return null;
        }

        string trimmed = wave.waveDescription.Trim();
        if (string.Equals(trimmed, Wave.DefaultWaveDescription, System.StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return trimmed;
    }

    private void Awake()
    {
        if (defaultSpawnPoint == null)
        {
            defaultSpawnPoint = transform;
        }

        if (onEnemySpawned == null) onEnemySpawned = new UnityEvent<GameObject>();
        if (onWaveStarted == null) onWaveStarted = new UnityEvent<int, int>();
        if (onWaveCompleted == null) onWaveCompleted = new UnityEvent<int>();
        if (onWaveCleared == null) onWaveCleared = new UnityEvent<int>();
        if (onAllWavesCompleted == null) onAllWavesCompleted = new UnityEvent();
        if (onMapChanged == null) onMapChanged = new UnityEvent<string>();

        activeWaveNumber = 0;
        allEntriesSpawnedForActiveWave = false;
        waveClearPending = false;
        activeLivingEnemies.Clear();
        scaledSummons.Clear();
    }

    private void OnEnable()
    {
        SubscribeToEvents();
    }

    private void OnDisable()
    {
        UnsubscribeFromEvents();
    }

    /// <summary>
    /// Subscribes to enemy lifecycle events to track live enemy count.
    /// Safe to call multiple times.
    /// </summary>
    public void SubscribeToEvents()
    {
        UnsubscribeFromEvents();

        BasicEnemy.OnAnyDied += HandleEnemyDied;
        BasicEnemy.OnAnyDestinationReached += HandleEnemyDestinationReached;
        CentipedeEnemy.OnAnyCentipedeSplit += HandleCentipedeSplit;
        EnemyRegistry.Added += HandleEnemyRegistered;
        EnemyRegistry.Removed += HandleEnemyUnregistered;
        CountRegisteredEnemies();
    }

    /// <summary>
    /// Unsubscribes from enemy lifecycle events.
    /// </summary>
    public void UnsubscribeFromEvents()
    {
        BasicEnemy.OnAnyDied -= HandleEnemyDied;
        BasicEnemy.OnAnyDestinationReached -= HandleEnemyDestinationReached;
        CentipedeEnemy.OnAnyCentipedeSplit -= HandleCentipedeSplit;
        EnemyRegistry.Added -= HandleEnemyRegistered;
        EnemyRegistry.Removed -= HandleEnemyUnregistered;
    }

    /// <summary>
    /// The one write path of the living-enemy tally: <paramref name="living"/> true puts the enemy in,
    /// false takes it out. Putting one in twice, or taking out one that is not in, changes nothing.
    /// </summary>
    private void SetLiving(GameObject enemy, bool living)
    {
        if (enemy == null)
        {
            return;
        }

        if (living)
        {
            activeLivingEnemies.Add(enemy);
        }
        else
        {
            activeLivingEnemies.Remove(enemy);
        }
    }

    // An enemy joined the registry (spawned, split off, raised as a husk, re-enabled): it is alive.
    private void HandleEnemyRegistered(BasicEnemy enemy)
    {
        if (enemy != null && enemy.IsActive)
        {
            SetLiving(enemy.gameObject, true);
        }
    }

    // An enemy left the registry without dying or reaching the Queen (disabled or unloaded): it is
    // out of the tally. No wave-clear check here, so a level being unloaded never "clears" a wave.
    private void HandleEnemyUnregistered(BasicEnemy enemy)
    {
        if (enemy != null)
        {
            SetLiving(enemy.gameObject, false);
        }
    }

    // Enemies registered before this spawner listened (placed in the scene by hand).
    private void CountRegisteredEnemies()
    {
        IReadOnlyList<BasicEnemy> registered = EnemyRegistry.All;
        for (int i = 0; i < registered.Count; i++)
        {
            HandleEnemyRegistered(registered[i]);
        }
    }

    /// <summary>
    /// Event handler invoked when any enemy dies.
    /// Decrements the live enemy counter and checks whether the wave has been cleared.
    /// </summary>
    public void HandleEnemyDied(BasicEnemy enemy)
    {
        if (enemy != null)
        {
            SetLiving(enemy.gameObject, false);
        }

        TryInvokeWaveCleared();
    }

    /// <summary>
    /// Event handler invoked when an enemy completes its path to the destination.
    /// Decrements the live enemy counter and checks whether the wave has been cleared.
    /// </summary>
    public void HandleEnemyDestinationReached(BasicEnemy enemy)
    {
        if (enemy != null)
        {
            SetLiving(enemy.gameObject, false);
        }

        TryInvokeWaveCleared();
    }

    /// <summary>
    /// Event handler invoked when a centipede enemy splits into child segments.
    /// Increments the live enemy counter by the number of spawned children.
    /// </summary>
    public void HandleCentipedeSplit(CentipedeEnemy parent, List<CentipedeEnemy> children)
    {
        if (children != null && children.Count > 0)
        {
            for (int i = 0; i < children.Count; i++)
            {
                if (children[i] != null)
                {
                    SetLiving(children[i].gameObject, true);
                }
            }
        }
    }

    private void Start()
    {
        if (autoDetectMapFromScene)
        {
            activeMapId = SceneManager.GetActiveScene().name;
        }

        // World Map hook: a battle started from the campaign map brings its own (scaled) waves.
        // With no map battle pending this is skipped and the spawner behaves exactly as before.
        if (MapBattle.TryConsume(out FightRequest fight))
        {
            activeWaves = new List<Wave>(fight.Waves);
            BeginMapHealthScaling(fight);
        }
        else
        {
            LoadMapConfiguration(activeMapId);
        }

        if (autoStartFirstWave)
        {
            StartNextWave();
        }
    }

    // ---- World Map battle scaling (only active when Start() consumed a pending map battle) ----
    private FightRequest mapFight; // the fight this spawner took; never changes while it plays
    private float mapHealthFactor = 1f;
    private int mapSpawnsTotal;
    private int mapSpawnsDone;

    private void BeginMapHealthScaling(FightRequest fight)
    {
        mapFight = fight;
        mapHealthFactor = fight.HealthFactor;
        mapSpawnsDone = 0;
        mapSpawnsTotal = 0;
        foreach (Wave wave in activeWaves)
        {
            foreach (EnemySpawnEntry entry in wave.enemies)
            {
                if (entry != null && entry.enemyPrefab != null) mapSpawnsTotal++;
            }
        }
        onEnemySpawned.AddListener(ScaleMapEnemyHealth);
    }

    private void ScaleMapEnemyHealth(GameObject enemy)
    {
        mapSpawnsDone++;
        // The boss is the last enemy spawned from the last wave of a boss list.
        // Campaign fights end some waves with a champion (a brute or a boss): the fight says so.
        bool isMapBoss = (mapFight.IsBoss || mapFight.LastEnemyIsChampion) && mapSpawnsDone == mapSpawnsTotal;
        ScaleHealth(enemy, mapHealthFactor * (isMapBoss ? mapFight.BossHealthFactor : 1f));

        // A champion brute is drawn bigger (1.4x); bosses keep their own size (scale 1).
        if (isMapBoss && mapFight.ChampionScale != 1f)
        {
            enemy.transform.localScale *= mapFight.ChampionScale;
        }
    }

    private static void ScaleHealth(GameObject enemy, double factor)
    {
        if (factor != 1.0 && enemy.TryGetComponent(out BasicEnemy basicEnemy))
        {
            basicEnemy.ScaleMaxHealth(factor);
        }
    }

    /// <summary>The World Map health factor every enemy of this fight gets (1 outside a map battle). The champion's extra is not in it.</summary>
    public float MapHealthFactor => mapHealthFactor;

    /// <summary>
    /// Loads the wave configuration for the given map ID and resets wave progress.
    /// </summary>
    /// <param name="mapId">Identifier for the map.</param>
    public void SetActiveMap(string mapId)
    {
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }

        activeMapId = mapId;
        LoadMapConfiguration(activeMapId);
        currentWaveIndex = 0;
        activeWaveNumber = 0;
        allEntriesSpawnedForActiveWave = false;
        waveClearPending = false;
        currentState = SpawnerState.Idle;
        activeLivingEnemies.Clear();
        scaledSummons.Clear();
        CountRegisteredEnemies(); // enemies still on the map keep holding the wave, as they did before

        onMapChanged?.Invoke(activeMapId);
        LogProgress($"[EnemySpawner] Active map changed to '{activeMapId}' with {activeWaves.Count} waves.");
    }

    /// <summary>
    /// Loads the wave data for the specified map identifier.
    /// Priority:
    /// 1. activeMapConfigOverride (if assigned)
    /// 2. scriptableMapConfigs matching mapId
    /// 3. inlineMapConfigs matching mapId
    /// </summary>
    private void LoadMapConfiguration(string mapId)
    {
        activeWaves = new List<Wave>();

        // 1. Check direct override
        if (activeMapConfigOverride != null)
        {
            activeWaves = activeMapConfigOverride.waves;
            return;
        }

        // 2. Search ScriptableObject list
        if (scriptableMapConfigs != null)
        {
            foreach (var config in scriptableMapConfigs)
            {
                if (config != null && string.Equals(config.mapId, mapId, System.StringComparison.OrdinalIgnoreCase))
                {
                    activeWaves = config.waves;
                    return;
                }
            }
        }

        // 3. Search Inline Inspector configurations
        if (inlineMapConfigs != null)
        {
            foreach (var inlineConfig in inlineMapConfigs)
            {
                if (inlineConfig != null && string.Equals(inlineConfig.mapId, mapId, System.StringComparison.OrdinalIgnoreCase))
                {
                    activeWaves = inlineConfig.waves;
                    return;
                }
            }
        }

        Debug.LogWarning($"[EnemySpawner] No wave configuration found for Map ID '{mapId}'.");
    }

    /// <summary>
    /// Prompts the spawner to begin the next wave.
    /// Can be wired to a UI Button OnClick() or invoked by game managers.
    /// </summary>
    [ContextMenu("Start Next Wave")]
    public void StartNextWave()
    {
        if (currentState == SpawnerState.Spawning)
        {
            Debug.LogWarning("[EnemySpawner] Cannot start next wave while a wave is currently spawning.");
            return;
        }

        if (currentState == SpawnerState.Completed)
        {
            LogProgress("[EnemySpawner] All waves for this map have already been completed.");
            return;
        }

        if (activeWaves == null || activeWaves.Count == 0)
        {
            Debug.LogWarning($"[EnemySpawner] No waves configured for active map '{activeMapId}'.");
            return;
        }

        if (currentWaveIndex >= activeWaves.Count)
        {
            currentState = SpawnerState.Completed;
            onAllWavesCompleted?.Invoke();
            return;
        }

        // Optional check if living enemies must be defeated first
        if (WaitingForClear)
        {
            Debug.LogWarning($"[EnemySpawner] Cannot start next wave: {LivingEnemyCount} enemies still alive.");
            return;
        }

        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
        }

        spawnCoroutine = StartCoroutine(SpawnWaveRoutine(currentWaveIndex));
    }

    /// <summary>
    /// Coroutine that iterates through the current wave's enemies one by one,
    /// waiting for the specified delay between each spawn.
    /// Pauses at the end of the wave and waits for the next prompt.
    /// </summary>
    private IEnumerator SpawnWaveRoutine(int waveIdx)
    {
        currentState = SpawnerState.Spawning;
        Wave wave = activeWaves[waveIdx];
        int completedWaveNumber = waveIdx + 1;
        activeWaveNumber = completedWaveNumber;
        allEntriesSpawnedForActiveWave = false;
        waveClearPending = true;

        LogProgress($"[EnemySpawner] Starting {wave.waveName} ({completedWaveNumber}/{activeWaves.Count}) with {wave.enemies.Count} enemies.");
        onWaveStarted?.Invoke(completedWaveNumber, activeWaves.Count);

        for (int i = 0; i < wave.enemies.Count; i++)
        {
            EnemySpawnEntry entry = wave.enemies[i];

            if (entry != null && entry.enemyPrefab != null)
            {
                SpawnEnemy(entry);
            }
            else
            {
                Debug.LogWarning($"[EnemySpawner] Wave '{wave.waveName}' entry #{i} has no enemy prefab assigned.");
            }

            if (i == wave.enemies.Count - 1)
            {
                allEntriesSpawnedForActiveWave = true;
                TryInvokeWaveCleared();
            }

            // Pause before the next enemy (or wait interval after the last enemy)
            if (entry != null && entry.delayBeforeNext > 0f)
            {
                yield return new WaitForSeconds(entry.delayBeforeNext);
            }
        }

        allEntriesSpawnedForActiveWave = true;

        // Wave spawning complete: mark wave as finished and pause
        currentWaveIndex++;

        LogProgress($"[EnemySpawner] Finished spawning {wave.waveName}. Pausing spawner until next wave is prompted.");
        onWaveCompleted?.Invoke(completedWaveNumber);

        if (currentWaveIndex >= activeWaves.Count)
        {
            currentState = SpawnerState.Completed;
            LogProgress("[EnemySpawner] All waves completed for active map!");
            onAllWavesCompleted?.Invoke();
        }
        else
        {
            // Pause and wait for prompt (StartNextWave)
            currentState = SpawnerState.WaitingForNextWave;
        }

        spawnCoroutine = null;
        TryInvokeWaveCleared();
    }

    /// <summary>
    /// Instantiates an enemy GameObject, tracks it, and increments the living enemy count.
    /// </summary>
    public GameObject SpawnEnemy(EnemySpawnEntry entry)
    {
        if (entry == null || entry.enemyPrefab == null)
        {
            return null;
        }

        Transform spawnPoint = entry.spawnPointOverride != null ? entry.spawnPointOverride : defaultSpawnPoint;
        Vector3 spawnPosition = spawnPoint != null ? spawnPoint.position : Vector3.zero;
        Quaternion spawnRotation = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;

        GameObject spawnedEnemy = Instantiate(entry.enemyPrefab, spawnPosition, spawnRotation, enemyContainer);
        GiveRoad(spawnedEnemy);
        SetLiving(spawnedEnemy, true);

        onEnemySpawned?.Invoke(spawnedEnemy);
        return spawnedEnemy;
    }

    // The level's road, looked up once for every enemy this spawner sends (null until the first spawn).
    private EnemyPath roadForSpawns;

    // The road comes with the enemy, set before its Start: BasicEnemy.Start then skips its own
    // scene search (about 0.4 ms a spawn). The same road and start as that search would give.
    // Enemies placed by hand in a scene still find the road themselves in Start.
    private void GiveRoad(GameObject spawnedEnemy)
    {
        if (roadForSpawns == null)
        {
            roadForSpawns = FindAnyObjectByType<EnemyPath>();
        }

        if (roadForSpawns != null && roadForSpawns.Waypoints != null && roadForSpawns.Waypoints.Count > 0
            && spawnedEnemy.TryGetComponent(out BasicEnemy enemy) && enemy.PathCoordinates.Count == 0)
        {
            enemy.SetPath(roadForSpawns.Waypoints, teleportToStart: false);
        }
    }

    /// <summary>
    /// Instantiates an enemy prefab directly at an optional spawn transform.
    /// Increments the living enemy counter.
    /// </summary>
    public GameObject SpawnEnemy(GameObject enemyPrefab, Transform spawnPointOverride = null)
    {
        if (enemyPrefab == null)
        {
            return null;
        }

        return SpawnEnemy(new EnemySpawnEntry
        {
            enemyPrefab = enemyPrefab,
            spawnPointOverride = spawnPointOverride
        });
    }

    /// <summary>
    /// Manually tracks an externally instantiated enemy, incrementing the living enemy count.
    /// </summary>
    public void TrackEnemy(GameObject enemy)
    {
        SetLiving(enemy, true);
    }

    /// <summary>
    /// Tracks an enemy another enemy called up mid-fight (the Moon Queen's Moon Ants) and gives it the
    /// World Map health scaling a spawned enemy gets, without the champion's extra. It does not count
    /// as a spawn, so the champion is still the last enemy of the last wave. Outside a map battle
    /// the factor is 1 and this only tracks it.
    /// </summary>
    public void TrackSummonedEnemy(GameObject enemy)
    {
        // Scaled once, however often it is passed in. Not "is it counted yet": a summon with a
        // RegisteredEnemy joined the tally by itself the moment it was made.
        if (enemy == null || !scaledSummons.Add(enemy))
        {
            return;
        }

        TrackEnemy(enemy);
        ScaleHealth(enemy, mapHealthFactor);
    }

    // Destroyed enemies read as null; a cached predicate, so pruning allocates nothing.
    private static readonly System.Predicate<GameObject> IsGone = enemy => enemy == null;

    // Summons that already have their World Map health (see TrackSummonedEnemy). Not a tally.
    private readonly HashSet<GameObject> scaledSummons = new HashSet<GameObject>();

    private void PruneGoneEnemies()
    {
        activeLivingEnemies.RemoveWhere(IsGone);
        scaledSummons.RemoveWhere(IsGone);
    }

    private void LogProgress(string message)
    {
        if (logProgress)
        {
            Debug.Log(message, this);
        }
    }

    private void TryInvokeWaveCleared()
    {
        if (!waveClearPending || !allEntriesSpawnedForActiveWave || LivingEnemyCount > 0)
        {
            return;
        }

        waveClearPending = false;
        LogProgress($"[EnemySpawner] Wave {activeWaveNumber} cleared (all living enemies defeated).");
        onWaveCleared?.Invoke(activeWaveNumber);
    }

    /// <summary>
    /// Allows external enemy logic (or health components) to notify the spawner when an enemy dies.
    /// Decrements the living enemy counter and checks whether the wave has been cleared.
    /// </summary>
    public void NotifyEnemyDefeated(GameObject enemy)
    {
        if (enemy != null && activeLivingEnemies.Contains(enemy))
        {
            SetLiving(enemy, false);
            TryInvokeWaveCleared();
        }
    }

    /// <summary>
    /// Immediately stops any active wave spawning.
    /// </summary>
    public void StopSpawning()
    {
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }

        allEntriesSpawnedForActiveWave = false;
        waveClearPending = false;
        currentState = SpawnerState.Idle;
    }
}