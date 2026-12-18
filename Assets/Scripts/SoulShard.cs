using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public sealed class SoulShard : MonoBehaviour
{
    [SerializeField, Min(0f)] private float magnetRange = 6f;
    [SerializeField, Min(0f)] private float acceleration = 24f;
    [SerializeField, Min(0f)] private float maxSpeed = 18f;

    private Rigidbody2D _body;
    private Transform _player;
    private Vector2 _velocity;
    private float _launchUntil;
    private float _radius;
    private int _groundMask;
    private bool _airborne;
    private bool _collected;

    private void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
        _body.bodyType = RigidbodyType2D.Kinematic;
        var collider = GetComponent<CircleCollider2D>();
        collider.isTrigger = true;
        _radius = collider.radius * Mathf.Abs(transform.lossyScale.y);
        _groundMask = LayerMask.GetMask("Ground");
    }

    public void Launch(Vector2 velocity)
    {
        _velocity = velocity;
        _airborne = true;
        _launchUntil = Time.time + .18f;
    }

    private void FixedUpdate()
    {
        if (_collected || RunEconomy.IsRunEnded) return;
        if (_player == null) _player = GameObject.FindGameObjectWithTag("Player")?.transform;

        float dt = Time.fixedDeltaTime;
        if (_player != null && Time.time >= _launchUntil)
        {
            float radius = Mathf.Max(0f, magnetRange + MetaProgression.MagnetRadius - 6f);
            if (RunPerks.Has(Perk.SoulHarvest)) radius *= 1.5f;
            Vector2 offset = (Vector2)_player.position - _body.position;
            if (offset.sqrMagnitude <= radius * radius)
            {
                _airborne = true;
                Vector2 desired = offset.normalized * Mathf.Min(maxSpeed, offset.magnitude / dt);
                _velocity = Vector2.MoveTowards(_velocity, desired, acceleration * dt);
                _body.MovePosition(_body.position + _velocity * dt);
                return;
            }
        }

        if (!_airborne) return;

        _velocity.y -= 16f * dt;
        Vector2 position = _body.position;
        Vector2 next = position + _velocity * dt;
        if (_velocity.y < 0f)
        {
            Vector2 origin = new Vector2(next.x, position.y);
            var floor = Physics2D.Raycast(origin, Vector2.down, position.y - next.y + _radius, _groundMask);
            if (floor.collider != null)
            {
                _airborne = false;
                _velocity = Vector2.zero;
                next.y = floor.point.y + _radius;
            }
        }
        _body.MovePosition(next);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_collected || RunEconomy.IsRunEnded) return;

        var body = other.attachedRigidbody;
        if (!other.CompareTag("Player") && (body == null || !body.CompareTag("Player"))) return;

        _collected = true;
        RunEconomy.AddSouls(1);
        GameAudio.Play("soul_pickup", transform.position, false, .42f);
        Destroy(gameObject);
    }
}
