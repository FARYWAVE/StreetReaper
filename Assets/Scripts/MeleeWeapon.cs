using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerController), typeof(HealthComponent))]
public sealed class MeleeWeapon : MonoBehaviour
{
    private const float SwingDuration = .16f;
    [SerializeField, Min(.1f)] private float reach = 1.2f;
    [SerializeField, Min(.1f)] private float cooldown = .6f;
    [SerializeField, Min(1)] private int damage = 3;
    [SerializeField, Min(0f)] private float knockback = 7f;
    [SerializeField] private LayerMask enemyLayers;
    [SerializeField] private Sprite slashSprite;

    private readonly List<Collider2D> _targets = new();
    private readonly HashSet<HealthComponent> _swingHits = new();
    private readonly HashSet<HealthComponent> _slideHits = new();
    private PlayerController _movement;
    private HealthComponent _health;
    private WeaponManager _manager;
    private Collider2D _body;
    private ContactFilter2D _targetFilter;
    private SpriteRenderer _slash;
    private Texture2D _generatedTexture;
    private Sprite _generatedSprite;
    private float _swingAt = float.NegativeInfinity;
    private float _facing = 1f;

    public bool CanSwing => isActiveAndEnabled && _health != null && !_health.IsDead && Time.time >= _swingAt + cooldown;
    public float CooldownRemaining01 => Mathf.Clamp01((_swingAt + cooldown - Time.time) / Mathf.Max(.01f, cooldown));

    private void Awake()
    {
        _movement = GetComponent<PlayerController>();
        _health = GetComponent<HealthComponent>();
        _manager = GetComponent<WeaponManager>();
        _body = GetComponent<Collider2D>();
        _targetFilter.SetLayerMask(enemyLayers.value != 0 ? enemyLayers.value : LayerMask.GetMask("Enemy"));
        _targetFilter.useTriggers = true;
    }

    private void Update()
    {
        if (_manager == null && QuickAttackPressed()) TrySwing();
    }

    private void LateUpdate() => UpdateSlash();

    internal static bool QuickAttackPressed() => Input.GetMouseButtonDown(1) ||
        Input.GetKeyDown(KeyCode.LeftAlt) || Input.GetKeyDown(KeyCode.RightAlt);

    public void TrySwing()
    {
        if (!CanSwing || Time.timeScale <= 0f || (GameManager.Instance != null && !GameManager.Instance.HasStarted)) return;
        Swing();
    }

    private void FixedUpdate()
    {
        if (!_movement.IsSliding || _health.IsDead)
        {
            _slideHits.Clear();
            return;
        }

        if (_body == null || !RunPerks.Has(Perk.SlideRam)) return;

        float direction = _movement.SlideDirection;
        Bounds bounds = _body.bounds;
        Vector2 center = bounds.center;
        center.x += direction * .18f;
        Vector2 size = bounds.size;
        size.x += .38f;
        Physics2D.OverlapBox(center, size, 0f, _targetFilter, _targets);
        if (HitTargets(_slideHits, 2, direction, DamageSource.Slide)) Impact();
    }

    private void Swing()
    {
        _swingAt = Time.time;
        _facing = _movement.IsFacingLeft ? -1f : 1f;
        Vector2 center = _body != null ? (Vector2)_body.bounds.center : (Vector2)transform.position;
        center.x += _facing * .12f;
        Physics2D.OverlapCircle(center, reach, _targetFilter, _targets);
        _swingHits.Clear();
        GameAudio.Play("melee_swing", transform.position, false, .75f);
        if (HitTargets(_swingHits, damage, _facing, DamageSource.Melee)) Impact();

        if (_slash == null) CreateSlash();
        _slash.transform.position = center;
        _slash.flipX = _facing < 0f;
        UpdateSlash();
    }

    private void Impact()
    {
        GameAudio.Play("melee_hit", transform.position, false, .82f);
        AutoScrollCamera.Punch();
    }

    private bool HitTargets(HashSet<HealthComponent> hit, int amount, float direction, DamageSource source)
    {
        bool hitEnemy = false;
        foreach (Collider2D target in _targets)
        {
            var health = target.GetComponentInParent<HealthComponent>();
            if (health == null || health == _health || health.IsDead ||
                (target.bounds.center.x - transform.position.x) * direction < -.12f || !hit.Add(health)) continue;

            health.TakeDamage(amount, source);
            if (!health.IsDead && target.attachedRigidbody != null)
            {
                Vector2 impulse = new Vector2(direction, .36f).normalized * knockback;
                target.attachedRigidbody.AddForce(impulse, ForceMode2D.Impulse);
            }
            hitEnemy = true;
        }
        return hitEnemy;
    }

    private void CreateSlash()
    {
        var view = new GameObject("MeleeSlash");
        view.transform.SetParent(transform, false);
        _slash = view.AddComponent<SpriteRenderer>();
        _slash.sprite = slashSprite != null ? slashSprite : GenerateSlash();
        var playerSprite = GetComponentInChildren<SpriteRenderer>();
        if (playerSprite != null && playerSprite != _slash)
        {
            _slash.sharedMaterial = playerSprite.sharedMaterial;
            _slash.sortingLayerID = playerSprite.sortingLayerID;
            _slash.sortingOrder = playerSprite.sortingOrder + 8;
        }
        int foreground = SortingLayer.NameToID("Foreground");
        if (foreground != 0) _slash.sortingLayerID = foreground;
    }

    private Sprite GenerateSlash()
    {
        const int size = 40;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                var point = new Vector2((x + .5f) / size * 2f - 1f, (y + .5f) / size * 2f - 1f);
                float angle = Mathf.Atan2(point.y, point.x);
                if (angle < -1.12f || angle > 1.02f) continue;
                float thickness = Mathf.Sin((angle + 1.12f) / 2.14f * Mathf.PI);
                float radius = point.magnitude;
                if (radius > .94f || radius < .94f - thickness * .26f) continue;
                pixels[y * size + x] = radius > .88f ? new Color32(222, 255, 241, 255) : new Color32(63, 248, 222, 172);
            }
        }

        _generatedTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        _generatedTexture.SetPixels32(pixels);
        _generatedTexture.Apply(false, true);
        _generatedSprite = Sprite.Create(_generatedTexture, new Rect(0f, 0f, size, size), new Vector2(.5f, .5f), 14f);
        return _generatedSprite;
    }

    private void UpdateSlash()
    {
        if (_slash == null) return;
        float frame = (Time.time - _swingAt) / SwingDuration;
        _slash.enabled = frame < 1f;
        if (!_slash.enabled)
        {
            _movement.SetStrikeStretch(0f);
            return;
        }

        _slash.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(48f, -38f, frame) * _facing);
        _slash.color = new Color(1f, 1f, 1f, Mathf.Lerp(.9f, 0f, frame));
        _movement.SetStrikeStretch(Mathf.Lerp(.19f, 0f, frame));
    }

    private void OnDisable()
    {
        if (_slash != null) _slash.enabled = false;
        if (_movement != null) _movement.SetStrikeStretch(0f);
        _slideHits.Clear();
    }

    private void OnDestroy()
    {
        if (_generatedSprite != null) Destroy(_generatedSprite);
        if (_generatedTexture != null) Destroy(_generatedTexture);
    }
}
