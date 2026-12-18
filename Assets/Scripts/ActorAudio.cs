using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(HealthComponent))]
public sealed class ActorAudio : MonoBehaviour
{
    [SerializeField] private string shotSound = "pistol";
    [SerializeField] private bool enemy;
    private ProjectileWeapon _weapon;
    private HealthComponent _health;
    private PlayerController _movement;
    private Rigidbody2D _body;
    private bool _grounded;
    private bool _sliding;
    private bool _started;
    private float _nextStep;
    private float _airSince;
    private int _step;

    private void Awake()
    {
        _weapon = GetComponent<ProjectileWeapon>();
        _health = GetComponent<HealthComponent>();
        _movement = GetComponent<PlayerController>();
        _body = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        if (_weapon != null) _weapon.Fired += OnFired;
        _health.OnDamaged += OnDamaged;
        _health.OnDeath += OnDeath;
    }

    private void OnDisable()
    {
        if (_weapon != null) _weapon.Fired -= OnFired;
        if (_health == null) return;
        _health.OnDamaged -= OnDamaged;
        _health.OnDeath -= OnDeath;
    }

    private void LateUpdate()
    {
        if (_movement == null || _body == null || Time.timeScale == 0 || _health.Health == 0) return;
        bool ground = _movement.IsGrounded;
        bool slide = _movement.IsSliding;
        if (!_started)
        {
            _started = true;
            _grounded = ground;
            _sliding = slide;
        }

        if (_grounded && !ground)
        {
            _airSince = Time.time;
            if (_body.linearVelocity.y > 1f) Sound("jump", 0.45f);
        }
        if (!_grounded && ground && Time.time - _airSince > 0.08f) Sound("land", 0.55f);
        if (!_sliding && slide) Sound("slide", 0.55f);
        if (ground && !slide && Mathf.Abs(_body.linearVelocity.x) > 0.5f && Time.time >= _nextStep)
        {
            Sound((++_step & 1) == 0 ? "step_a" : "step_b", 0.28f);
            _nextStep = Time.time + 0.24f;
        }
        _grounded = ground;
        _sliding = slide;
    }

    private void OnFired() => Sound(shotSound, enemy ? 0.45f : 0.65f);

    private void OnDamaged()
    {
        if (!_health.IsDead && _health.LastDamageSource != DamageSource.Melee) Sound("hit", enemy ? 0.5f : 0.7f);
    }

    private void OnDeath() => Sound(enemy ? "enemy_down" : "player_down", enemy ? 0.55f : 0.75f);
    private void Sound(string name, float volume) => GameAudio.Play(name, transform.position, enemy, volume);
}
