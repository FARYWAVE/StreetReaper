using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(HealthComponent))]
public sealed class ChaserAI : MonoBehaviour
{
    [SerializeField] private SpriteRenderer bodySprite;
    [SerializeField, Min(0f)] private float detectionRange = 6f;
    [SerializeField, Min(0f)] private float patrolDistance = 2f;
    [SerializeField, Min(0f)] private float patrolSpeed = 1.7f;
    [SerializeField, Min(0f)] private float chaseSpeed = 4.2f;
    [SerializeField, Min(0f)] private float dashSpeed = 11f;
    [SerializeField, Min(0f)] private float dashDuration = .35f;
    [SerializeField, Min(0f)] private float dashCooldown = 1.2f;
    [SerializeField, Min(.05f)] private float windupDuration = .24f;

    private Transform _player;
    private Rigidbody2D _body;
    private HealthComponent _health;
    private Collider2D _collider;
    private int _groundMask;
    private float _originX;
    private float _direction = -1f;
    private float _dashUntil;
    private float _windupUntil;
    private float _nextDash;
    private float _speedMultiplier = 1f;
    private Vector3 _spriteScale;

    private void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
        _health = GetComponent<HealthComponent>();
        _collider = GetComponent<Collider2D>();
        _groundMask = LayerMask.GetMask("Ground");
        _originX = transform.position.x;
        if (bodySprite == null) bodySprite = GetComponentInChildren<SpriteRenderer>();
        if (bodySprite != null) _spriteScale = bodySprite.transform.localScale;
    }

    public void SetMoveSpeedMultiplier(float multiplier) => _speedMultiplier = multiplier;

    private void FixedUpdate()
    {
        if (_health.IsDead) return;
        var game = GameManager.Instance;
        if (game != null && !game.HasStarted) return;

        if (_player == null) _player = GameObject.FindGameObjectWithTag("Player")?.transform;

        if (_windupUntil > 0f && Time.time >= _windupUntil)
        {
            _windupUntil = 0f;
            if (HasGroundAhead(_direction)) _dashUntil = Time.time + dashDuration;
            _nextDash = Time.time + dashDuration + dashCooldown;
        }

        float speed = patrolSpeed;
        if (Time.time < _dashUntil)
        {
            speed = dashSpeed;
        }
        else if (_windupUntil > 0f)
        {
            speed = 0f;
        }
        else if (_player != null && ((Vector2)(_player.position - transform.position)).sqrMagnitude <= detectionRange * detectionRange)
        {
            float delta = _player.position.x - transform.position.x;
            if (Mathf.Abs(delta) > .05f) _direction = Mathf.Sign(delta);
            speed = chaseSpeed;
            if (Time.time >= _nextDash && HasGroundAhead(_direction))
            {
                _windupUntil = Time.time + windupDuration;
                speed = 0f;
            }
        }
        else if (patrolDistance <= 0f)
        {
            speed = 0f;
        }
        else
        {
            if ((transform.position.x - _originX) * _direction >= patrolDistance || !HasGroundAhead(_direction))
                _direction = -_direction;
            if (!HasGroundAhead(_direction)) speed = 0f;
        }

        if (speed > 0f && !HasGroundAhead(_direction))
        {
            speed = 0f;
            _dashUntil = 0f;
        }
        float acceleration = _windupUntil > 0f || Time.time < _dashUntil ? 70f : 15f;
        Vector2 velocity = _body.linearVelocity;
        if (velocity.x != 0f && !HasGroundAhead(Mathf.Sign(velocity.x))) velocity.x = 0f;
        velocity.x = Mathf.MoveTowards(velocity.x, _direction * speed * _speedMultiplier, acceleration * Time.fixedDeltaTime);
        _body.linearVelocity = velocity;
        if (bodySprite != null) bodySprite.flipX = _direction < 0f;
    }

    private void LateUpdate()
    {
        if (bodySprite == null) return;
        float charge = !_health.IsDead && _windupUntil > 0f ? Mathf.Clamp01(1f - (_windupUntil - Time.time) / windupDuration) : 0f;
        bodySprite.transform.localScale = Vector3.Scale(_spriteScale, new Vector3(1f + .16f * charge, 1f - .26f * charge, 1f));
    }

    private void OnDisable()
    {
        if (bodySprite != null) bodySprite.transform.localScale = _spriteScale;
    }

    private bool HasGroundAhead(float direction)
    {
        Bounds bounds = _collider.bounds;
        float lead = bounds.extents.x + .18f + Mathf.Abs(_body.linearVelocity.x) * Time.fixedDeltaTime;
        Vector2 origin = new Vector2(bounds.center.x + direction * lead, bounds.min.y + .12f);
        return Physics2D.Raycast(origin, Vector2.down, .45f, _groundMask).collider != null;
    }
}
