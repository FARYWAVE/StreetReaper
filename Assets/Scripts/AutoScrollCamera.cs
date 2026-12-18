using UnityEngine;

[RequireComponent(typeof(Camera))]
public class AutoScrollCamera : MonoBehaviour
{
    [SerializeField, Min(0f)] private float scrollSpeed = 3f;
    [SerializeField, Min(0.01f)] private float acceleration = 2.5f;
    [SerializeField, Min(0.01f)] private float orthographicSize = 5f;
    [SerializeField, Min(0f)] private float leadDistance = 1.25f;

    private const float KickDistance = .15f;
    private const float KickDuration = .05f;
    private const float PunchDistance = .15f;
    private const float PunchDuration = .08f;

    private static AutoScrollCamera _active;
    private Camera _camera;
    private Rigidbody2D _player;
    private ProjectileWeapon _weapon;
    private float _scrollX;
    private float _speed;
    private float _lead;
    private float _leadVelocity;
    private float _kickUntil;
    private float _punchUntil;

    private void Awake()
    {
        _camera = GetComponent<Camera>();
        _scrollX = transform.position.x;
        _camera.orthographicSize = orthographicSize;
    }

    private void OnEnable()
    {
        _active = this;
        BindPlayer();
    }

    private void Start()
    {
        BindPlayer();
        if (!_player) return;

        float leftViewWidth = orthographicSize * _camera.aspect * .95f;
        _scrollX = Mathf.Min(_scrollX, _player.position.x + leftViewWidth - 1.25f);
        ApplyPosition(_scrollX);
    }

    private void OnDisable()
    {
        if (_active == this) _active = null;
        if (_weapon) _weapon.Fired -= OnPlayerShot;
        _weapon = null;
        _player = null;
    }

    private void BindPlayer()
    {
        if (_player) return;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (!player) return;

        _player = player.GetComponent<Rigidbody2D>();
        if (_weapon) return;
        _weapon = player.GetComponent<ProjectileWeapon>();
        if (_weapon) _weapon.Fired += OnPlayerShot;
    }

    private void LateUpdate()
    {
        var game = GameManager.Instance;
        if ((game && !game.HasStarted) || Time.deltaTime <= 0f) return;

        BindPlayer();
        float dt = Time.deltaTime;
        _speed = Mathf.MoveTowards(_speed, scrollSpeed, acceleration * dt);
        _scrollX += _speed * dt;

        float targetLead = 0f;
        if (_player)
        {
            float pace = Mathf.InverseLerp(scrollSpeed * .75f, scrollSpeed + 4f, _player.linearVelocity.x);
            float margin = Mathf.InverseLerp(-orthographicSize * _camera.aspect + 1f, -1f, _player.position.x - _scrollX);
            targetLead = leadDistance * pace * margin;
        }
        _lead = Mathf.SmoothDamp(_lead, targetLead, ref _leadVelocity, .2f, Mathf.Infinity, dt);

        float kick = Pulse(_kickUntil, KickDuration);
        float zoom = Pulse(_punchUntil, PunchDuration);
        ApplyPosition(_scrollX + _lead - KickDistance * kick);
        _camera.orthographicSize = orthographicSize - PunchDistance * zoom;
    }

    private void ApplyPosition(float x)
    {
        Vector3 position = transform.position;
        position.x = x;
        transform.position = position;
    }

    private void OnPlayerShot()
    {
        _kickUntil = Time.time + KickDuration;
    }

    public static void Punch()
    {
        if (_active) _active._punchUntil = Time.time + PunchDuration;
    }

    private static float Pulse(float until, float duration)
    {
        float amount = Mathf.Clamp01((until - Time.time) / duration);
        return amount * amount * (3f - 2f * amount);
    }
}
