using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(50)]
public class ShooterAI : MonoBehaviour
{
    [SerializeField] private ProjectileWeapon weapon;
    [SerializeField] private float shootRange = 10f;
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField, Min(0f)] private float moveSpeed;
    
    private Transform _player;
    private Rigidbody2D _body;
    private Collider2D _collider;
    private int _groundMask;
    private WeaponAim _aim;
    private Camera _camera;
    private ContactFilter2D _coverFilter;
    private readonly List<RaycastHit2D> _coverHits = new();
    private float _moveSpeedMultiplier = 1f;

    private void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
        _collider = GetComponent<Collider2D>();
        _groundMask = LayerMask.GetMask("Ground", "Obstacle");
        _aim = GetComponent<WeaponAim>();
        _coverFilter.SetLayerMask(obstacleLayer.value | LayerMask.GetMask("Obstacle", "Ground"));
        _coverFilter.useTriggers = false;
    }

    private void OnEnable() => SetFiringEnabled(false);
    private void OnDisable() => SetFiringEnabled(false);

    private void SetFiringEnabled(bool enabled)
    {
        if (weapon != null) weapon.SetFiringEnabled(enabled);
    }

    public void SetMoveSpeedMultiplier(float multiplier)
    {
        _moveSpeedMultiplier = multiplier;
    }

    public void SetFiringIntervalMultiplier(float multiplier)
    {
        if (weapon != null) weapon.SetIntervalMultiplier(multiplier, .5f);
    }

    private void FixedUpdate()
    {
        if (_body == null || _player == null || moveSpeed <= 0f || WaitingForStart()) return;

        float distance = _player.position.x - transform.position.x;
        Vector2 velocity = _body.linearVelocity;
        float direction = Mathf.Abs(distance) < 4f ? -Mathf.Sign(distance) : Mathf.Abs(distance) > 8f ? Mathf.Sign(distance) : 0f;
        float targetSpeed = direction != 0f && HasGroundAhead(direction) ? direction * moveSpeed * _moveSpeedMultiplier : 0f;
        if (velocity.x != 0f && !HasGroundAhead(Mathf.Sign(velocity.x))) velocity.x = 0f;
        velocity.x = Mathf.MoveTowards(velocity.x, targetSpeed, 8f * Time.fixedDeltaTime);
        _body.linearVelocity = velocity;
    }

    private bool HasGroundAhead(float direction)
    {
        if (_collider == null) return false;
        Bounds bounds = _collider.bounds;
        float lead = bounds.extents.x + .18f + Mathf.Abs(_body.linearVelocity.x) * Time.fixedDeltaTime;
        var origin = new Vector2(bounds.center.x + direction * lead, bounds.min.y + .12f);
        return Physics2D.Raycast(origin, Vector2.down, .38f, _groundMask).collider != null;
    }

    private void LateUpdate()
    {
        if (!weapon) return;
        if (!_player) _player = GameObject.FindGameObjectWithTag("Player")?.transform;

        bool canAim = _player && Time.timeScale > 0f && !WaitingForStart() && IsOnScreen();
        SetFiringEnabled(canAim);
        if (!canAim) return;

        if (_aim != null) _aim.AimAt(_player.position);
        Vector2 target = _player.position;
        Vector2 muzzle = weapon.FireOrigin;
        if (weapon.CanShoot && ((Vector2)transform.position - target).sqrMagnitude <= shootRange * shootRange &&
            HasLineOfSight(muzzle, target)) weapon.Fire((target - muzzle).normalized);
    }

    private bool IsOnScreen()
    {
        if (_camera == null || !_camera.isActiveAndEnabled) _camera = Camera.main;
        if (!_camera) return false;

        Vector3 viewport = _camera.WorldToViewportPoint(transform.position);
        return viewport.z > 0f && viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f;
    }

    private static bool WaitingForStart()
    {
        var game = GameManager.Instance;
        return game != null && !game.HasStarted;
    }
    
    private bool HasLineOfSight(Vector2 muzzle, Vector2 target)
    {
        return !HasCoverBetween(transform.position, muzzle) && !HasCoverBetween(muzzle, target);
    }

    private bool HasCoverBetween(Vector2 from, Vector2 to)
    {
        Vector2 offset = to - from;
        float distance = offset.magnitude;
        if (distance <= .001f) return false;

        int count = Physics2D.Raycast(from, offset / distance, _coverFilter, _coverHits, distance);
        for (int i = 0; i < count; i++)
            if (!_coverHits[i].collider.transform.IsChildOf(transform)) return true;
        return false;
    }
    
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, shootRange);
    }
}
