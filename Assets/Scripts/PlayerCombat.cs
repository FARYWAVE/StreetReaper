using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    [SerializeField] private ProjectileWeapon weapon;

    private Camera _mainCamera;
    private HealthComponent _health;
    private WeaponAim _aim;
    private WeaponManager _manager;

    public bool CanShoot => isActiveAndEnabled && weapon != null && weapon.CanShoot;

    private void Awake()
    {
        _mainCamera = Camera.main;
        _health = GetComponent<HealthComponent>();
        _aim = GetComponent<WeaponAim>();
        _manager = GetComponent<WeaponManager>();

        if (weapon == null)
        {
            weapon = GetComponent<ProjectileWeapon>();
        }
    }

    private void Update()
    {
        if (_manager == null && Input.GetMouseButtonDown(0)) TryShoot();
    }

    public void TryShoot()
    {
        if (!CanShoot || Time.timeScale <= 0f || (_health != null && _health.IsDead) ||
            (GameManager.Instance != null && !GameManager.Instance.HasStarted)) return;

        if (_mainCamera == null) _mainCamera = Camera.main;
        if (_mainCamera == null) return;

        Ray ray = _mainCamera.ScreenPointToRay(Input.mousePosition);
        var plane = new Plane(Vector3.forward, transform.position);
        if (!plane.Raycast(ray, out float distance)) return;

        Vector3 target = ray.GetPoint(distance);
        if (_aim != null) _aim.AimAt(target);
        Vector2 shootDirection = target - weapon.FireOrigin;
        if (shootDirection.sqrMagnitude >= .0001f) weapon.Fire(shootDirection.normalized);
    }
}
