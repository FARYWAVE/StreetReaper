using UnityEngine;

public class ProjectileWeapon : MonoBehaviour
{
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float fireRate;
    [SerializeField] private LayerMask targetLayer;
    
    private float _nextFireTime;
    
    public bool CanShoot => Time.time >= _nextFireTime;

    public void Fire(Vector2 direction)
    {
        if (!CanShoot || projectilePrefab == null) return;
        
        _nextFireTime = Time.time + fireRate;
        
        Transform spawnTransform = firePoint != null ? firePoint : transform;
        GameObject bullet = Instantiate(projectilePrefab, spawnTransform.position, Quaternion.identity);

        if (bullet.TryGetComponent<Projectile>(out var projectile))
        {
            projectile.Setup(direction.normalized, targetLayer);
        }
    }
}
