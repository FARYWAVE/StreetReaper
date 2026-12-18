using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-200)]
public class GameManager : MonoBehaviour
{
    [SerializeField] private GameObject deathScreenUI;
    
    [SerializeField] private HealthComponent playerHealth;

    private HealthComponent _observedHealth;
    private bool _isPlayerDead;
    private bool _startInputBlocked;
    private bool _restartQueued;
    private float _runStartedAt;
    
    public static GameManager Instance { get; private set; }
    public bool HasStarted { get; private set; }
    public bool IsPlayerDead => _isPlayerDead;
    public float RunElapsedSeconds => HasStarted ? Time.time - _runStartedAt : 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        CombatStats.Reset();
        RunEconomy.ResetRun();
    }

    private void OnEnable()
    {
        BindPlayerHealth();
    }

    private void Start()
    {
        BindPlayerHealth();
    }

    private void BindPlayerHealth()
    {
        if (Instance != this || _observedHealth != null) return;
        if (playerHealth == null)
        {
            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerHealth = playerObj.GetComponent<HealthComponent>();
            }
        }
        if (playerHealth == null) return;

        _observedHealth = playerHealth;
        _observedHealth.OnDeath += OnPlayerDeath;
        if (_observedHealth.IsDead) OnPlayerDeath();
    }

    private void OnDisable()
    {
        if (_observedHealth != null) _observedHealth.OnDeath -= OnPlayerDeath;
        _observedHealth = null;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            RestartLevel();
            return;
        }

        if (!_startInputBlocked && !HasStarted &&
            (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.Space) ||
             Input.GetKeyDown(KeyCode.LeftAlt) || Input.GetKeyDown(KeyCode.RightAlt) ||
             Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))) TryStartRun();
    }

    public void SetStartInputBlocked(bool blocked)
    {
        _startInputBlocked = blocked;
    }

    public void TryStartRun()
    {
        if (HasStarted || _startInputBlocked || _isPlayerDead || Time.timeScale <= 0f) return;

        _runStartedAt = Time.time;
        HasStarted = true;
    }

    public void RestartLevel()
    {
        if (_restartQueued) return;
        _restartQueued = true;
        GameAudio.Play("restart", Vector3.zero, false, 0.65f);
        Time.timeScale = 1;
        
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void StopTime()
    {
        Time.timeScale = 0;
    }

    private void OnPlayerDeath()
    {
        if (_isPlayerDead) return;
        _isPlayerDead = true;
        RunEconomy.BankRun();
        StopTime();
    }
}
