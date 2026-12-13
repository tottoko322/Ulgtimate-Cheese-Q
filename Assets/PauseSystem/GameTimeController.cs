using UnityEngine;
using UnityEngine.SceneManagement;

// All pause and hit-stop requests share this owner of Time.timeScale.
public class GameTimeController : MonoBehaviour
{
    public static GameTimeController Instance { get; private set; }
    public static bool IsPaused => Instance != null && Instance.paused;
    public static bool IsGameplayBlocked => Instance != null
        && (Instance.paused || Instance.hitStopRemaining > 0f);

    private bool paused;
    private float hitStopRemaining;

    public static GameTimeController GetOrCreate()
    {
        if (Instance == null)
        {
            GameTimeController existing = FindFirstObjectByType<GameTimeController>();
            if (existing != null)
                Instance = existing;
            else
                Instance = new GameObject("GameTimeController").AddComponent<GameTimeController>();
        }
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    public void SetPaused(bool value)
    {
        paused = value;
        ApplyTimeScale();
    }

    // Overlapping hit stops keep the longest remaining request.
    public void RequestHitStop(float duration)
    {
        hitStopRemaining = Mathf.Max(hitStopRemaining, Mathf.Max(0f, duration));
        ApplyTimeScale();
    }

    private void Update()
    {
        // Keep the remaining hit stop while the pause menu is open.
        if (!paused && hitStopRemaining > 0f)
            hitStopRemaining = Mathf.Max(0f, hitStopRemaining - Time.unscaledDeltaTime);
        ApplyTimeScale();
    }

    public void ResetForSceneChange()
    {
        paused = false;
        hitStopRemaining = 0f;
        ApplyTimeScale();
    }

    private void ApplyTimeScale()
    {
        float scale = paused || hitStopRemaining > 0f ? 0f : 1f;
        if (Time.timeScale != scale)
            Time.timeScale = scale;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            ResetForSceneChange();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance != this)
            return;
        Instance = null;
        Time.timeScale = 1f;
    }
}
