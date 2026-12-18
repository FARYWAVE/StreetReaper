using UnityEngine;

[RequireComponent(typeof(HealthComponent))]
public sealed class ActorAnimation : MonoBehaviour
{
    [SerializeField] private Animator bodyAnimator;
    [SerializeField] private bool enemy;
    [SerializeField] private float deathLifetime = 1.2f;

    private HealthComponent _health;
    private Rigidbody2D _body;
    private PlayerController _movement;
    private bool _dead;
    private int _lastHealth;

    private static readonly int Moving = Animator.StringToHash("IsMoving");
    private static readonly int Sliding = Animator.StringToHash("IsSliding");
    private static readonly int Hit = Animator.StringToHash("Hit");
    private static readonly int Dead = Animator.StringToHash("IsDead");

    private void Awake()
    {
        _health = GetComponent<HealthComponent>();
        _body = GetComponent<Rigidbody2D>();
        _movement = GetComponent<PlayerController>();
        _lastHealth = _health.MaxHealth;
    }

    private void OnEnable()
    {
        _health.OnHealthChanged += OnHealthChanged;
        _health.OnDeath += OnDeath;
    }

    private void OnDisable()
    {
        if (_health == null) return;
        _health.OnHealthChanged -= OnHealthChanged;
        _health.OnDeath -= OnDeath;
    }

    private void Update()
    {
        if (bodyAnimator == null || _dead) return;

        if (enemy && _body != null)
        {
            bodyAnimator.SetBool(Moving, Mathf.Abs(_body.linearVelocity.x) > 0.2f);
        }

        if (!enemy && _movement != null)
        {
            bodyAnimator.SetBool(Sliding, _movement.IsSliding);
        }
    }

    private void OnHealthChanged(int current, int maximum)
    {
        if (enemy && current > 0 && current < _lastHealth && bodyAnimator != null)
            bodyAnimator.SetTrigger(Hit);
        _lastHealth = current;
    }

    private void OnDeath()
    {
        if (!enemy || _dead) return;
        _dead = true;
        CombatStats.RegisterKill();
        if (bodyAnimator != null) bodyAnimator.SetBool(Dead, true);
        foreach (var collider in GetComponents<Collider2D>()) collider.enabled = false;
        if (_body != null) _body.simulated = false;
        var shooter = GetComponent<ShooterAI>();
        if (shooter != null) shooter.enabled = false;
        var damage = GetComponent<ContactDamager>();
        if (damage != null) damage.enabled = false;
        var weapon = GetComponent<ProjectileWeapon>();
        if (weapon != null) weapon.enabled = false;
        var aim = GetComponent<WeaponAim>();
        if (aim != null) aim.enabled = false;
        var weaponView = transform.Find("WeaponPivot");
        if (weaponView != null) weaponView.gameObject.SetActive(false);
        Destroy(gameObject, deathLifetime);
    }
}
