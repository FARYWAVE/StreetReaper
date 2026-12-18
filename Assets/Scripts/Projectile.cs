using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float speed = 15f;
    [SerializeField] private int damage = 1;
    [SerializeField] private float lifeTime = 4f;
    [SerializeField] private float knockbackForce = 2f;
    
    private LayerMask _targetLayer;
    private Rigidbody2D _rb;
    private CircleCollider2D _hitbox;
    private Camera _camera;
    private Vector2 _moveDirection;
    private Vector2 _previousPosition;
    private float _damageBonus;
    private float _maxLifetime;
    private float _lastBounceTime = float.NegativeInfinity;
    private DamageSource _damageSource;
    private bool _canRicochet;
    private bool _playerOwned;
    private bool _spent;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _hitbox = GetComponent<CircleCollider2D>();
    }

    private void Start()
    {
        Destroy(gameObject, _maxLifetime > 0f ? Mathf.Min(_maxLifetime, lifeTime) : lifeTime);
    }

    public void Setup(Vector2 direction, LayerMask layer, float damageBonus = 0f, bool ricochet = false,
        DamageSource source = DamageSource.Projectile, float maxLifetime = 0f, bool playerOwned = false)
    {
        _targetLayer = layer;
        _damageBonus = damageBonus;
        _canRicochet = ricochet;
        _damageSource = source;
        _maxLifetime = maxLifetime;
        _playerOwned = playerOwned || source == DamageSource.Shatter;
        _previousPosition = transform.position;
        SetDirection(direction);
    }

    private void SetDirection(Vector2 direction)
    {
        _moveDirection = direction.normalized;
        if (_rb != null) _rb.linearVelocity = _moveDirection * speed;
        float angle = Mathf.Atan2(_moveDirection.y, _moveDirection.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    private void FixedUpdate()
    {
        if (_rb != null && _canRicochet) _previousPosition = _rb.position;
    }

    private void Update()
    {
        if (!_spent && OutsidePlayerViewport(transform.position)) Spend();
    }

    private bool OutsidePlayerViewport(Vector3 worldPosition)
    {
        if (!_playerOwned) return false;
        if (_camera == null || !_camera.isActiveAndEnabled) _camera = Camera.main;
        if (_camera == null) return false;

        Vector3 viewport = _camera.WorldToViewportPoint(worldPosition);
        return viewport.x > 1.02f || viewport.y > 1.05f || viewport.y < -.05f;
    }

    private bool CanDamageTarget(HealthComponent health, Rigidbody2D body)
    {
        if (!_playerOwned) return true;
        if (_camera == null) return false;

        Vector3 position = health.transform.position;
        if (body != null && body.transform == health.transform)
        {
            Vector2 physicsPosition = body.position;
            position = new Vector3(physicsPosition.x, physicsPosition.y, position.z);
        }
        Vector3 viewport = _camera.WorldToViewportPoint(position);
        return viewport.z > 0f && viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (_spent) return;

        if (_playerOwned)
        {
            Vector3 position = transform.position;
            if (_rb != null)
            {
                Vector2 physicsPosition = _rb.position;
                position = new Vector3(physicsPosition.x, physicsPosition.y, position.z);
            }
            if (OutsidePlayerViewport(position))
            {
                Spend();
                return;
            }
        }

        int layer = collision.gameObject.layer;
        if (layer == gameObject.layer) return;

        if ((_targetLayer.value & (1 << layer)) != 0)
        {
            var health = collision.GetComponentInParent<HealthComponent>();
            if (health != null && (health.IsDead || !CanDamageTarget(health, collision.attachedRigidbody))) return;
            if (health != null) health.TakeDamage(damage + _damageBonus, _damageSource);
            if (collision.attachedRigidbody != null && (health == null || !health.IsDead))
            {
                Vector2 push = (_moveDirection + Vector2.up * 0.25f).normalized * knockbackForce;
                collision.attachedRigidbody.AddForce(push, ForceMode2D.Impulse);
            }
            Spend();
        }
        else if (!collision.isTrigger)
        {
            bool ground = collision.CompareTag("Ground") || layer == LayerMask.NameToLayer("Ground");
            if (ground)
            {
                if (Time.fixedTime == _lastBounceTime) return;
                if (_canRicochet && _rb != null && _hitbox != null) Bounce(collision);
                else Spend();
            }
            else if (layer == LayerMask.NameToLayer("Obstacle")) Spend();
        }
    }

    private void Bounce(Collider2D ground)
    {
        _canRicochet = false;
        _lastBounceTime = Time.fixedTime;
        float radius = _hitbox.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
        float distance = Vector2.Distance(_previousPosition, _rb.position) + radius + 0.01f;
        var hit = Physics2D.CircleCast(_previousPosition, radius, _moveDirection, distance, 1 << ground.gameObject.layer);
        Vector2 normal;
        if (hit.collider == ground && hit.distance > 0f)
        {
            normal = hit.normal;
            _rb.position = hit.centroid + normal * 0.01f;
        }
        else
        {
            var overlap = ground.Distance(_hitbox);
            normal = overlap.isValid && overlap.normal.sqrMagnitude > 0.1f ? overlap.normal : -_moveDirection;
            if (Vector2.Dot(normal, _moveDirection) > 0f) normal = -normal;
            _rb.position = _previousPosition + normal * 0.01f;
        }
        SetDirection(Vector2.Reflect(_moveDirection, normal));
    }

    private void Spend()
    {
        _spent = true;
        Destroy(gameObject);
    }
}
