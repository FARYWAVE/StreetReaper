using UnityEngine;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(HealthComponent))]
public sealed class EnemyScaler : MonoBehaviour
{
    [SerializeField] private EnemyKind kind;

    private HealthComponent _health;
    private ChaserAI _swarmer;
    private ShooterAI _shooter;
    private Camera _camera;
    private int _timeTier = -1;
    private bool _encountered;

    private void Awake()
    {
        _health = GetComponent<HealthComponent>();
        _health.AddMaxHealth(MetaProgression.TotalLevels / 3);
        _swarmer = GetComponent<ChaserAI>();
        _shooter = GetComponent<ShooterAI>();
        _encountered = EnemyCatalog.HasEncountered(kind);
    }

    private void Update()
    {
        if (_health.IsDead) return;
        var game = GameManager.Instance;
        if (game == null || !game.HasStarted) return;

        int tier = Mathf.FloorToInt(game.RunElapsedSeconds / 45f);
        if (_timeTier != tier)
        {
            _timeTier = tier;
            if (_swarmer != null) _swarmer.SetMoveSpeedMultiplier(1f + tier * .03f);
            if (_shooter != null) _shooter.SetFiringIntervalMultiplier(Mathf.Pow(.95f, tier));
        }

        if (_encountered) return;
        if (_camera == null) _camera = Camera.main;
        if (_camera == null) return;

        Vector3 view = _camera.WorldToViewportPoint(transform.position);
        if (view.z <= 0f || view.x < 0f || view.x > 1f || view.y < 0f || view.y > 1f) return;

        _encountered = true;
        EnemyCatalog.RecordEncounter(kind);
    }
}
