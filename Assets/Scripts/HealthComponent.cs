using System;
using UnityEngine;

public enum DamageSource
{
    Other,
    Melee,
    Projectile,
    Slide,
    Shatter
}

public class HealthComponent : MonoBehaviour
{
    public event Action<int, int> OnHealthChanged;
    public event Action OnDamaged;
    public event Action OnDeath;

    private double _health;
    private bool _isDead;
    
    [SerializeField] private int maxHealth;
    
    public int Health => (int)Math.Ceiling(_health);
    public int MaxHealth => maxHealth;
    public bool IsDead => _isDead;
    public DamageSource LastDamageSource { get; private set; }

    private void Awake()
    {
        if (CompareTag("Player"))
            maxHealth = MetaProgression.GetStartingMaxHealth(maxHealth);

        _health = maxHealth;
    }

    public void AddMaxHealth(int amount)
    {
        if (amount <= 0 || _isDead) return;

        int increase = (int)Math.Min(amount, (long)int.MaxValue - maxHealth);
        maxHealth += increase;
        _health += increase;
        OnHealthChanged?.Invoke(Health, maxHealth);
    }

    public void TakeDamage(int damage) => ApplyDamage(damage, DamageSource.Other);

    public void TakeDamage(int damage, DamageSource source) => ApplyDamage(damage, source);

    public void TakeDamage(float damage, DamageSource source = DamageSource.Other) => ApplyDamage(damage, source);

    private void ApplyDamage(double damage, DamageSource source)
    {
        if (_isDead || double.IsNaN(damage) || damage <= 0) return;

        LastDamageSource = source;
        _health = Math.Max(0, _health - damage);
        bool died = _health <= 0;
        _isDead = died;
        OnDamaged?.Invoke();
        OnHealthChanged?.Invoke(Health, maxHealth);
        if (died) OnDeath?.Invoke();
    }

    [ContextMenu("Debug Kill Player")]
    public void Kill()
    {
        ApplyDamage(Math.Max(1, _health), DamageSource.Other);
    }
}
