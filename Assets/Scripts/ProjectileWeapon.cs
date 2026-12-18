using UnityEngine;

public class ProjectileWeapon : MonoBehaviour
{
    public event System.Action Fired;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float fireRate;
    [SerializeField] private LayerMask targetLayer;
    
    private float _nextFireTime;
    private float _intervalMultiplier = 1f;
    private float _minimumInterval;
    private float _firingDisabledAt;
    private bool _firingEnabled = true;
    
    public bool CanShoot => isActiveAndEnabled && _firingEnabled && Time.time >= _nextFireTime;
    public Vector3 FireOrigin => firePoint != null ? firePoint.position : transform.position;
    public Transform FirePoint => firePoint;

    public void SetIntervalMultiplier(float multiplier, float minimumInterval = 0f)
    {
        _intervalMultiplier = Mathf.Max(0f, multiplier);
        _minimumInterval = Mathf.Max(0f, minimumInterval);
    }

    public void SetFiringEnabled(bool enabled)
    {
        if (_firingEnabled == enabled) return;

        if (enabled) _nextFireTime += Mathf.Max(0f, Time.time - _firingDisabledAt);
        else _firingDisabledAt = Time.time;
        _firingEnabled = enabled;
    }

    public void Fire(Vector2 direction)
    {
        if (!CanShoot || projectilePrefab == null) return;

        bool player = CompareTag("Player");
        bool heavyCaliber = player && RunPerks.Has(Perk.HeavyCaliber);
        float interval = fireRate * _intervalMultiplier;
        if (heavyCaliber) interval /= 0.9f;
        _nextFireTime = Time.time + Mathf.Max(_minimumInterval, interval);
        
        Transform spawnTransform = firePoint != null ? firePoint : transform;
        GameObject bullet = Instantiate(projectilePrefab, spawnTransform.position, Quaternion.identity);

        if (bullet.TryGetComponent<Projectile>(out var projectile))
        {
            float bonus = player ? MetaProgression.DamageBonus + (heavyCaliber ? 1f : 0f) : 0f;
            projectile.Setup(direction, targetLayer, bonus, player && RunPerks.Has(Perk.Ricochet), playerOwned: player);
        }
        Fired?.Invoke();
    }
}
